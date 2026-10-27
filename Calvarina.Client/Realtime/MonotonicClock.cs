using System.Diagnostics;

namespace Calvarina.Client.Realtime;

/// <summary>Orologio locale monotono in ms: non risente dei cambi d'ora del telefono.</summary>
public static class MonotonicClock
{
    private static readonly double TicksToMs = 1000.0 / Stopwatch.Frequency;
    private static readonly long Origin = Stopwatch.GetTimestamp();

    public static double NowMs => (Stopwatch.GetTimestamp() - Origin) * TicksToMs;
}
