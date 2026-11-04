namespace calvarina.Services.Audio;

/// <summary>Trillo "bandiera catturata" (do-mi-sol) generato una volta come file WAV.</summary>
public static class FlagChime
{
    public static string EnsureFile(global::Android.Content.Context context) =>
        WavFile.Ensure(context, "flag_captured.wav", () => Build(new[] { 523.0, 659.0, 784.0 }));

    // Note brevi con attacco/rilascio per evitare "click".
    private static List<short> Build(double[] freqs)
    {
        const int sampleRate = WavFile.SampleRate;
        int noteSamples = (int)(0.13 * sampleRate);
        int gapSamples = (int)(0.03 * sampleRate);
        var samples = new List<short>();

        foreach (var f in freqs)
        {
            for (int i = 0; i < noteSamples; i++)
            {
                double env = Math.Min(1.0, i / (sampleRate * 0.01));
                env = Math.Min(env, Math.Min(1.0, (noteSamples - i) / (sampleRate * 0.03)));
                samples.Add((short)(Math.Sin(2.0 * Math.PI * f * i / sampleRate) * env * 0.5 * short.MaxValue));
            }
            samples.AddRange(Enumerable.Repeat((short)0, gapSamples));
        }
        return samples;
    }
}
