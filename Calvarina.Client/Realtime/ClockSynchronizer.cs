using Calvarina.Contracts.Realtime;
using Calvarina.Contracts.Realtime.Messages;

namespace Calvarina.Client.Realtime;

/// <summary>
/// Sincronizza l'orologio del telefono con quello del server, con la stessa tecnica di NTP
/// e dei giochi online: per ogni ping si misurano ritardo (rtt) e differenza (offset); si tengono
/// gli ultimi campioni e si usa la mediana degli offset dei campioni più veloci, che sono quelli
/// meno disturbati dal lag. Così tutti i telefoni concordano sull'istante di inizio partita.
/// </summary>
public sealed class ClockSynchronizer
{
    private const int BurstPings = 10;
    private const int MaxSamples = 20;
    private const int BestSamples = 5;
    private static readonly TimeSpan BurstInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan SteadyInterval = TimeSpan.FromSeconds(3);

    private readonly RealtimeClient _client;
    private readonly List<(double Rtt, double Offset)> _samples = new();
    private readonly object _lock = new();
    private CancellationTokenSource? _pinger;
    private double _offset;

    public ClockSynchronizer(RealtimeClient client)
    {
        _client = client;
        _client.Connected += StartPinging;
        _client.Disconnected += StopPinging;
        _client.MessageReceived += OnMessage;
    }

    public bool IsSynced { get; private set; }
    /// <summary>Ritardo di andata e ritorno migliore misurato di recente (ms).</summary>
    public double BestRoundTripMs { get; private set; }

    /// <summary>Ora attuale nell'orologio del server (ms).</summary>
    public double ServerNowMs => MonotonicClock.NowMs + _offset;

    private void StartPinging()
    {
        StopPinging();
        var cts = new CancellationTokenSource();
        _pinger = cts;
        _ = Task.Run(async () =>
        {
            try
            {
                for (int i = 0; i < BurstPings && !cts.IsCancellationRequested; i++)
                {
                    SendPing();
                    await Task.Delay(BurstInterval, cts.Token);
                }
                while (!cts.IsCancellationRequested)
                {
                    SendPing();
                    await Task.Delay(SteadyInterval, cts.Token);
                }
            }
            catch (OperationCanceledException) { }
        });
    }

    private void StopPinging()
    {
        _pinger?.Cancel();
        _pinger = null;
    }

    private void SendPing() =>
        _client.SendLazy(() => RealtimeJson.Serialize(MessageTypes.TimePing, new TimePingMessage { T0 = MonotonicClock.NowMs }));

    private void OnMessage(RealtimeEnvelope envelope, double receivedAt)
    {
        if (envelope.Type != MessageTypes.TimePong) return;
        var pong = RealtimeJson.Read<TimePongMessage>(envelope);
        if (pong == null) return;

        double rtt = (receivedAt - pong.T0) - (pong.T2 - pong.T1);
        double offset = ((pong.T1 - pong.T0) + (pong.T2 - receivedAt)) / 2.0;

        lock (_lock)
        {
            _samples.Add((rtt, offset));
            if (_samples.Count > MaxSamples) _samples.RemoveAt(0);

            var best = _samples.OrderBy(s => s.Rtt).Take(BestSamples).ToList();
            var offsets = best.Select(s => s.Offset).OrderBy(o => o).ToList();
            _offset = offsets[offsets.Count / 2];
            BestRoundTripMs = best[0].Rtt;
            IsSynced = true;
        }
    }
}
