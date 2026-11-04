namespace calvarina.Services.Audio;

/// <summary>Scrive campioni PCM 16 bit mono in un file WAV (usato per i suoni generati dall'app).</summary>
public static class WavFile
{
    public const int SampleRate = 22050;

    /// <summary>Crea il file la prima volta e ne restituisce il percorso.</summary>
    public static string Ensure(global::Android.Content.Context context, string fileName, Func<IReadOnlyList<short>> build)
    {
        var dir = Path.Combine(context.FilesDir?.AbsolutePath ?? ".", "sounds");
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, fileName);
        if (!File.Exists(path)) File.WriteAllBytes(path, Encode(build()));
        return path;
    }

    private static byte[] Encode(IReadOnlyList<short> samples)
    {
        using var ms = new MemoryStream();
        using (var w = new BinaryWriter(ms))
        {
            w.Write("RIFF"u8.ToArray());
            w.Write(36 + samples.Count * 2);
            w.Write("WAVEfmt "u8.ToArray());
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(SampleRate);
            w.Write(SampleRate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write("data"u8.ToArray());
            w.Write(samples.Count * 2);
            foreach (var s in samples) w.Write(s);
        }
        return ms.ToArray();
    }
}
