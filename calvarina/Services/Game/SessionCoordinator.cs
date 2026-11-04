using calvarina.Services.Audio;
using calvarina.Services.Cards;
using calvarina.Services.Settings;
using calvarina.Services.Ui;
using Calvarina.Client.Session;
using Calvarina.Contracts.Enums;
using Calvarina.Contracts.Realtime.Messages;

namespace calvarina.Services.Game;

/// <summary>
/// Collega la sessione con il server al resto dell'app: salva e conferma le carte ricevute,
/// risponde alle richieste di carte, ricorda il gettone di rientro, mostra messaggi e fa i suoni.
/// </summary>
public sealed class SessionCoordinator
{
    private readonly GameSession _session;
    private readonly ReceivedCardsStore _receivedCards;
    private readonly SavedCardsStore _savedCards;
    private readonly AppPreferences _preferences;
    private readonly NoticeService _notices;
    private readonly SoundService _sound;
    private readonly GameFlowState _flow;

    public SessionCoordinator(GameSession session, ReceivedCardsStore receivedCards, SavedCardsStore savedCards,
        AppPreferences preferences, NoticeService notices, SoundService sound, GameFlowState flow, GameSignals signals)
    {
        _session = session;
        _receivedCards = receivedCards;
        _savedCards = savedCards;
        _preferences = preferences;
        _notices = notices;
        _sound = sound;
        _flow = flow;
        _ = signals; // creato qui per essere attivo da subito

        session.CardsReceived += OnCardsReceived;
        session.CardsRequested += OnCardsRequested;
        session.ResumeTokenChanged += OnResumeTokenChanged;
        session.NoticeReceived += n => _notices.Show(n.Text, n.Level);
        session.ScanResultReceived += OnScanResult;
        session.GameEventReceived += OnGameEvent;
        session.Kicked += OnKicked;
    }

    private void OnCardsReceived(CardsPushMessage message)
    {
        bool changed = message.Version != _receivedCards.Version;
        _receivedCards.Replace(message);
        _session.AckCards(message.Version);
        if (changed) _notices.Show($"Carte ricevute dal server: {message.Cards.Count}", NoticeLevel.Success);
    }

    private void OnCardsRequested(string requestId)
    {
        var cards = _savedCards.ToDtos();
        _session.UploadCards(requestId, cards);
        _notices.Show($"Il server ha prelevato le carte salvate su questo telefono ({cards.Count}).", NoticeLevel.Info);
    }

    private void OnResumeTokenChanged(string? token)
    {
        _preferences.ResumeToken = token ?? "";
        _preferences.ResumeServer = token == null ? "" : _session.ServerUri?.ToString() ?? "";
    }

    private void OnScanResult(ScanResultMessage result)
    {
        bool ok = result.Outcome == ScanOutcome.Accepted;
        if (ok) _sound.Success(); else _sound.Error();
        _notices.Show(result.Message, ok ? NoticeLevel.Success : NoticeLevel.Warning);
    }

    private void OnGameEvent(GameEventMessage evt)
    {
        switch (evt.Kind)
        {
            case GameEventKinds.FlagCaptured: _sound.FlagCaptured(); break;
            case GameEventKinds.BombArmed:
                if (_session.Snapshot?.Settings.Bomb.AlarmOnDevices != false) _sound.Alarm();
                break;
            case GameEventKinds.BombArming:
            case GameEventKinds.DominationChanged:
            case GameEventKinds.CountdownCancelled: _sound.Beep(); break;
        }
        var level = evt.Kind == GameEventKinds.EmergencyStop ? NoticeLevel.Error : NoticeLevel.Info;
        _notices.Show(evt.Text, level, 5000);
    }

    private void OnKicked(string reason)
    {
        _flow.ExitMessage = reason;
        _notices.Show(reason, NoticeLevel.Error, 6000);
    }
}
