namespace calvarina.Services.Audio;

/// <summary>Trillo "bandiera catturata" (do-mi-sol) generato una volta come file WAV.</summary>
public static class FlagChime
{
    public static string EnsureFile(global::Android.Content.Context context)
    {
        var dir = Path.Combine(context.FilesDir?.AbsolutePath ?? ".", "sounds");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "flag_captured.wav");
        if (!File.Exists(path)) File.WriteAllBytes(path, Build(new[] { 523.0, 659.0, 784.0 }));
        return path;
    }

    // PCM 16 bit mono 22050 Hz, con attacco/rilascio per evitare "click".
    private static byte[] Build(double[] freqs)
    {
        const int sampleRate = 22050;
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

        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms))
        {
            w.Write("RIFF"u8.ToArray());
            w.Write(36 + samples.Count * 2);
            w.Write("WAVEfmt "u8.ToArray());
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(sampleRate);
            w.Write(sampleRate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write("data"u8.ToArray());
            w.Write(samples.Count * 2);
            foreach (var s in samples) w.Write(s);
        }
        return ms.ToArray();
    }
}
