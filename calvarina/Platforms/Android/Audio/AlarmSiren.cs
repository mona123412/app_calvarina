namespace calvarina.Services.Audio;

/// <summary>Sirena "bomba innescata" (sale e scende per qualche secondo, stile videogioco) generata come WAV.</summary>
public static class AlarmSiren
{
    private const double Seconds = 4.0;
    private const double SweepSeconds = 0.5;
    private const double LowHz = 620;
    private const double HighHz = 1150;

    public static string EnsureFile(global::Android.Content.Context context) =>
        WavFile.Ensure(context, "bomb_alarm.wav", Build);

    private static List<short> Build()
    {
        const int rate = WavFile.SampleRate;
        int count = (int)(Seconds * rate);
        var samples = new List<short>(count);
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            double t = (double)i / rate;
            double sweep = t % SweepSeconds / SweepSeconds;
            phase += 2.0 * Math.PI * (LowHz + (HighHz - LowHz) * sweep) / rate;
            // qualche armonica per un suono più "metallico" e udibile all'aperto
            double value = (Math.Sin(phase) + 0.35 * Math.Sin(2 * phase) + 0.2 * Math.Sin(3 * phase)) / 1.55;
            double env = Math.Min(1.0, Math.Min(t / 0.02, (Seconds - t) / 0.05));
            samples.Add((short)(value * env * 0.7 * short.MaxValue));
        }
        return samples;
    }
}
