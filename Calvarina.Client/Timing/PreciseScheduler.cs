using Calvarina.Client.Realtime;

namespace Calvarina.Client.Timing;

/// <summary>
/// Attende fino a un istante dell'orologio del server con precisione di circa un millisecondo:
/// attesa "lunga" con Task.Delay fino a ~40 ms prima, poi attesa attiva (i timer del sistema
/// hanno una granularità di diversi ms, troppa per un avvio sincronizzato). Il calcolo viene
/// ripetuto a ogni giro, così eventuali correzioni dell'offset vengono applicate fino all'ultimo.
/// </summary>
public static class PreciseScheduler
{
    private const double SpinWindowMs = 40;

    public static Task WaitUntilServerTimeAsync(ClockSynchronizer clock, double serverTimeMs, CancellationToken ct) =>
        Task.Run(async () =>
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                double remaining = serverTimeMs - clock.ServerNowMs;
                if (remaining <= 0) return;
                if (remaining > SpinWindowMs) await Task.Delay(TimeSpan.FromMilliseconds(remaining - SpinWindowMs + 5), ct);
                else Thread.Yield();
            }
        }, ct);
}
