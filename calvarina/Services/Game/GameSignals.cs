using calvarina.Services.Audio;
using Calvarina.Client.Session;
using Calvarina.Client.Timing;
using Calvarina.Contracts.Enums;
using Calvarina.Contracts.State;

namespace calvarina.Services.Game;

/// <summary>
/// Segnali a tempo della partita. Il server annuncia l'istante esatto di inizio (e di fine):
/// ogni telefono, con l'orologio sincronizzato, fa partire fischio e schermata di gioco
/// esattamente in quell'istante, senza dipendere da quando arriva il messaggio (lag).
/// </summary>
public sealed class GameSignals
{
    private readonly GameSession _session;
    private readonly SoundService _sound;
    private CancellationTokenSource? _startCts;
    private CancellationTokenSource? _endCts;
    private double? _scheduledStart;
    private double? _scheduledEnd;
    private double? _locallyStartedAt;
    private bool _endWhistlePlayed;
    private GamePhase _previousPhase = GamePhase.Lobby;

    public GameSignals(GameSession session, SoundService sound)
    {
        _session = session;
        _sound = sound;
        _session.SnapshotChanged += OnSnapshot;
    }

    /// <summary>Scatta nell'istante preciso di inizio (o ripresa) della partita.</summary>
    public event Action? LocalGameStarted;

    /// <summary>True se l'istante di inizio annunciato in questo snapshot è già scattato sul telefono.</summary>
    public bool HasLocallyStarted(GameSnapshotDto snapshot) =>
        snapshot.Timing.StartAtMs is { } at && _locallyStartedAt == at;

    private void OnSnapshot()
    {
        var snapshot = _session.Snapshot;
        if (snapshot == null) return;
        var phase = snapshot.Phase;

        if (phase == GamePhase.Countdown && snapshot.Timing.StartAtMs is { } startAt && startAt != _scheduledStart)
            ScheduleStart(startAt);
        if (phase is GamePhase.Lobby or GamePhase.PreGame or GamePhase.Results)
            CancelStart();

        if (phase == GamePhase.InGame && snapshot.Timing.EndAtMs is { } endAt && endAt != _scheduledEnd)
            ScheduleEnd(endAt);
        if (phase == GamePhase.InGame && snapshot.Timing.EndAtMs == null)
            CancelEnd(); // tempo sospeso (bomba innescata)

        // Uscita dal gioco per qualunque motivo (fine anticipata, emergenza, stop round): fischio di fine.
        bool wasPlaying = _previousPhase == GamePhase.InGame || (_previousPhase == GamePhase.Countdown && _locallyStartedAt != null);
        if (wasPlaying && phase is GamePhase.PreGame or GamePhase.Results or GamePhase.Lobby)
        {
            CancelEnd();
            if (!_endWhistlePlayed) _sound.GameEnd();
            _endWhistlePlayed = true;
        }
        _previousPhase = phase;
    }

    private void ScheduleStart(double startAt)
    {
        CancelStart();
        _scheduledStart = startAt;
        _sound.PrepareWhistles();
        var cts = new CancellationTokenSource();
        _startCts = cts;
        var clock = _session.Clock;

        // bip negli ultimi 3 secondi (disattivabili), poi fischio d'inizio (sempre)
        for (int s = 3; s >= 1; s--)
        {
            double beepAt = startAt - s * 1000;
            if (beepAt > clock.ServerNowMs)
                _ = RunAt(clock, beepAt, cts.Token, _sound.Beep);
        }
        _ = RunAt(clock, startAt, cts.Token, () =>
        {
            _sound.GameStart();
            _locallyStartedAt = startAt;
            _endWhistlePlayed = false;
            LocalGameStarted?.Invoke();
        });
    }

    private void ScheduleEnd(double endAt)
    {
        CancelEnd();
        _scheduledEnd = endAt;
        var cts = new CancellationTokenSource();
        _endCts = cts;
        _ = RunAt(_session.Clock, endAt, cts.Token, () =>
        {
            if (_endWhistlePlayed) return;
            _endWhistlePlayed = true;
            _sound.GameEnd();
        });
    }

    private void CancelStart()
    {
        _startCts?.Cancel();
        _startCts = null;
        _scheduledStart = null;
    }

    private void CancelEnd()
    {
        _endCts?.Cancel();
        _endCts = null;
        _scheduledEnd = null;
    }

    private static async Task RunAt(Calvarina.Client.Realtime.ClockSynchronizer clock, double serverTimeMs, CancellationToken ct, Action action)
    {
        try
        {
            await PreciseScheduler.WaitUntilServerTimeAsync(clock, serverTimeMs, ct);
            if (!ct.IsCancellationRequested) action();
        }
        catch (OperationCanceledException) { }
    }
}
