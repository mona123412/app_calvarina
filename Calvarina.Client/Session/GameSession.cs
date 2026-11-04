using Calvarina.Client.Connection;
using Calvarina.Client.Realtime;
using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Lobby;
using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;
using Calvarina.Contracts.State;

namespace Calvarina.Client.Session;

/// <summary>
/// Sessione del telefono con il server: connessione, ingresso in squadra, stato ricevuto
/// e azioni di gioco. Dopo una disconnessione si riconnette e riprende il proprio posto da sola.
/// Gli eventi arrivano da thread in background: l'interfaccia deve riportarli sul suo thread.
/// </summary>
public sealed class GameSession
{
    private readonly RealtimeClient _realtime = new();
    private readonly LobbyApiClient _lobbyApi = new();
    private TaskCompletionSource<JoinOutcome>? _pendingJoin;

    public GameSession()
    {
        Clock = new ClockSynchronizer(_realtime);
        _realtime.Connected += OnConnected;
        _realtime.Disconnected += () => ConnectionChanged?.Invoke();
        _realtime.MessageReceived += OnMessage;
    }

    public ClockSynchronizer Clock { get; }
    public Uri? ServerUri { get; private set; }
    public bool IsConnected => _realtime.IsConnected;
    public GameSnapshotDto? Snapshot { get; private set; }
    /// <summary>Dati riservati a questo telefono (es. il codice della sua bandiera), aggiornati con ogni snapshot.</summary>
    public PrivateInfoMessage PrivateInfo { get; private set; } = new();

    public int? DeviceId { get; private set; }
    public string? ResumeToken { get; private set; }
    public string DeviceName { get; private set; } = "";
    public int TeamId { get; private set; }
    public bool IsJoined => DeviceId.HasValue;

    public GamePhase Phase => Snapshot?.Phase ?? GamePhase.Lobby;
    public TeamDto? MyTeam => Snapshot?.Teams.FirstOrDefault(t => t.Id == TeamId);
    public DeviceDto? MyDevice => Snapshot?.Devices.FirstOrDefault(d => d.Id == DeviceId);

    public event Action? ConnectionChanged;
    public event Action? SnapshotChanged;
    public event Action<string>? Kicked;
    public event Action<ScanResultMessage>? ScanResultReceived;
    public event Action<NoticeMessage>? NoticeReceived;
    public event Action<GameEventMessage>? GameEventReceived;
    public event Action<CardsPushMessage>? CardsReceived;
    public event Action<string>? CardsRequested;
    /// <summary>Il gettone per riprendere il posto è cambiato (l'app lo salva).</summary>
    public event Action<string?>? ResumeTokenChanged;

    /// <summary>Verifica l'indirizzo e apre la connessione realtime.</summary>
    public async Task<string?> ConnectAsync(Uri baseUri, CancellationToken ct = default)
    {
        await DisconnectAsync();
        var lobby = await _lobbyApi.GetLobbyAsync(baseUri, ct);
        if (lobby == null) return "Server non raggiungibile a questo indirizzo.";

        ServerUri = baseUri;
        Snapshot = lobby.Snapshot;
        _realtime.Start(ServerAddress.ToWebSocket(baseUri));
        SnapshotChanged?.Invoke();
        return null;
    }

    public async Task DisconnectAsync()
    {
        DeviceId = null;
        await _realtime.StopAsync();
        ServerUri = null;
        Snapshot = null;
        PrivateInfo = new PrivateInfoMessage();
        ConnectionChanged?.Invoke();
    }

    /// <summary>Entra nel server con nome e squadra (o riprende il posto con il gettone salvato).</summary>
    public async Task<JoinOutcome> JoinAsync(string name, int teamId, string? resumeToken)
    {
        if (!_realtime.IsConnected)
        {
            // la connessione può impiegare un attimo dopo ConnectAsync
            for (int i = 0; i < 30 && !_realtime.IsConnected; i++) await Task.Delay(100);
            if (!_realtime.IsConnected) return JoinOutcome.Fail("Connessione al server non riuscita.");
        }

        _pendingJoin = new TaskCompletionSource<JoinOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        DeviceName = name.Trim();
        TeamId = teamId;
        ResumeToken = resumeToken;
        SendJoin();
        try { return await _pendingJoin.Task.WaitAsync(TimeSpan.FromSeconds(6)); }
        catch (TimeoutException) { return JoinOutcome.Fail("Il server non ha risposto."); }
    }

    /// <summary>Esce dal server (libera il nome) e chiude la connessione.</summary>
    public async Task LeaveAsync()
    {
        if (IsJoined) _realtime.Send(MessageTypes.Leave, null);
        await Task.Delay(150);
        ResumeToken = null;
        ResumeTokenChanged?.Invoke(null);
        await DisconnectAsync();
    }

    // ── Azioni ──
    public void SetReady(bool ready) => _realtime.Send(MessageTypes.SetReady, new SetReadyMessage { Ready = ready });
    public void TeamCheckIn(string uid) => _realtime.Send(MessageTypes.TeamCheckIn, new ScanMessage { Uid = uid });
    public void CancelCountdown() => _realtime.Send(MessageTypes.CancelCountdown, null);
    public void EmergencyStop() => _realtime.Send(MessageTypes.EmergencyStop, null);
    public void ReportDeath() => _realtime.Send(MessageTypes.ReportDeath, null);
    public void ScanFlagCard(string uid) => _realtime.Send(MessageTypes.FlagScan, new ScanMessage { Uid = uid });
    public void ScanFlagCode(string code) => _realtime.Send(MessageTypes.FlagScan, new ScanMessage { Code = code });
    public void ArmBomb(string uid) => _realtime.Send(MessageTypes.BombArmScan, new ScanMessage { Uid = uid });
    public void AckCards(int version) => _realtime.Send(MessageTypes.CardsAck, new CardsAckMessage { Version = version });
    public void UploadCards(string requestId, List<CardDto> cards) =>
        _realtime.Send(MessageTypes.CardsUpload, new CardsUploadMessage { RequestId = requestId, Cards = cards });

    // ── Ricezione ──

    private void OnConnected()
    {
        _realtime.Send(MessageTypes.Hello, new HelloMessage { Role = ClientRole.Device });
        // Riconnessione dopo un'interruzione: si riprende il proprio posto con il gettone.
        if (DeviceId.HasValue) SendJoin();
        ConnectionChanged?.Invoke();
    }

    private void SendJoin() => _realtime.Send(MessageTypes.Join, new JoinMessage { Name = DeviceName, TeamId = TeamId, ResumeToken = ResumeToken });

    private void OnMessage(RealtimeEnvelope e, double receivedAt)
    {
        switch (e.Type)
        {
            case MessageTypes.Snapshot:
                if (RealtimeJson.Read<GameSnapshotDto>(e) is { } snapshot)
                {
                    Snapshot = snapshot;
                    SnapshotChanged?.Invoke();
                }
                break;

            case MessageTypes.PrivateInfo:
                if (RealtimeJson.Read<PrivateInfoMessage>(e) is { } info)
                {
                    PrivateInfo = info;
                    SnapshotChanged?.Invoke();
                }
                break;
            case MessageTypes.Joined:
                if (RealtimeJson.Read<JoinedMessage>(e) is { } joined)
                {
                    DeviceId = joined.DeviceId;
                    DeviceName = joined.Name;
                    TeamId = joined.TeamId;
                    ResumeToken = joined.ResumeToken;
                    ResumeTokenChanged?.Invoke(ResumeToken);
                    _pendingJoin?.TrySetResult(JoinOutcome.Success);
                    SnapshotChanged?.Invoke();
                }
                break;

            case MessageTypes.JoinRejected:
                var reason = RealtimeJson.Read<JoinRejectedMessage>(e)?.Reason ?? "Ingresso rifiutato.";
                if (_pendingJoin?.TrySetResult(JoinOutcome.Fail(reason)) != true && DeviceId.HasValue)
                {
                    // il rientro automatico è stato rifiutato (es. espulsi mentre si era scollegati)
                    DeviceId = null;
                    Kicked?.Invoke(reason);
                }
                break;

            case MessageTypes.Kicked:
                DeviceId = null;
                ResumeToken = null;
                ResumeTokenChanged?.Invoke(null);
                Kicked?.Invoke(RealtimeJson.Read<KickedMessage>(e)?.Reason ?? "Sei stato espulso.");
                _ = DisconnectAsync();
                break;

            case MessageTypes.CardsPush:
                if (RealtimeJson.Read<CardsPushMessage>(e) is { } cards) CardsReceived?.Invoke(cards);
                break;

            case MessageTypes.CardsRequest:
                if (RealtimeJson.Read<CardsRequestMessage>(e) is { } request) CardsRequested?.Invoke(request.RequestId);
                break;

            case MessageTypes.ScanResult:
                if (RealtimeJson.Read<ScanResultMessage>(e) is { } scan) ScanResultReceived?.Invoke(scan);
                break;

            case MessageTypes.Notice:
                if (RealtimeJson.Read<NoticeMessage>(e) is { } notice) NoticeReceived?.Invoke(notice);
                break;

            case MessageTypes.GameEvent:
                if (RealtimeJson.Read<GameEventMessage>(e) is { } evt) GameEventReceived?.Invoke(evt);
                break;
        }
    }
}
