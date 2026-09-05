using Android.Content;
using Android.Media;
using Android.OS;
using calvarina.Services;
using System.IO;

namespace calvarina
{
    /// <summary>
    /// Player audio nativo Android. Riproduce gli mp3 dei fischi con
    /// MediaPlayer (indipendente dalle politiche di autoplay del WebView,
    /// che bloccano l'audio JS su molti telefoni) e il trillo "bandiera
    /// catturata" da un piccolo WAV generato a runtime, sempre via MediaPlayer.
    /// </summary>
    public sealed class AndroidNativeSoundPlayer : INativeSoundPlayer
    {
        public void PlayWhistleStart() => PlayRaw(Resource.Raw.fischio_inizio_partita);
        public void PlayWhistleEnd() => PlayRaw(Resource.Raw.triplice_fischio_fine_partita);

        private void PlayRaw(int resourceId)
        {
            if (MainThread.IsMainThread)
                PlayRawCore(resourceId);
            else
                MainThread.BeginInvokeOnMainThread(() => PlayRawCore(resourceId));
        }

        private void PlayRawCore(int resourceId)
        {
            try
            {
                var ctx = Android.App.Application.Context;
                var mp = MediaPlayer.Create(ctx, resourceId);
                if (mp == null) return;
                mp.Completion += (s, e) => (s as MediaPlayer)?.Release();
                mp.Start();
            }
            catch
            {
                // il suono non deve mai rompere il flusso di gioco
            }
        }

        public void PlayFlagCaptured()
        {
            if (MainThread.IsMainThread)
                PlayFlagCore();
            else
                MainThread.BeginInvokeOnMainThread(PlayFlagCore);
        }

        private void PlayFlagCore()
        {
            try
            {
                var mp = new MediaPlayer();
                mp.SetDataSource(EnsureFlagWavPath());
                mp.Prepare();
                mp.Completion += (s, e) => (s as MediaPlayer)?.Release();
                mp.Start();
            }
            catch
            {
                // il suono non deve mai rompere il flusso di gioco
            }
        }

        // ── WAV "bandiera catturata" generato a runtime ──

        private static string? _flagWavPath;

        private static string EnsureFlagWavPath()
        {
            if (_flagWavPath != null && File.Exists(_flagWavPath))
                return _flagWavPath;

            var dir = Path.Combine(Android.App.Application.Context.FilesDir?.AbsolutePath ?? ".", "sounds");
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "flag_captured.wav");
            if (!File.Exists(path))
                File.WriteAllBytes(path, BuildFlagWav(new[] { 523.0, 659.0, 784.0 }));
            _flagWavPath = path;
            return path;
        }

        // Arpeggio ascendente (do-mi-sol) in PCM 16-bit mono 22050 Hz.
        private static byte[] BuildFlagWav(double[] freqs)
        {
            const int sampleRate = 22050;
            const double noteDur = 0.13;
            const double gap = 0.03;
            const double amp = 0.5;

            int noteSamples = (int)(noteDur * sampleRate);
            int gapSamples = (int)(gap * sampleRate);
            int total = (noteSamples + gapSamples) * freqs.Length + gapSamples;
            var samples = new short[total];
            int idx = 0;

            for (int n = 0; n < freqs.Length; n++)
            {
                double f = freqs[n];
                for (int i = 0; i < noteSamples; i++)
                {
                    // inviluppo con attacco/rilascio per evitare "click"
                    double env = Math.Min(1.0, i / (sampleRate * 0.01));
                    env = Math.Min(env, Math.Min(1.0, (noteSamples - i) / (sampleRate * 0.03)));
                    double v = Math.Sin(2.0 * Math.PI * f * i / sampleRate) * env * amp;
                    samples[idx++] = (short)(v * short.MaxValue);
                }
                for (int i = 0; i < gapSamples; i++)
                    samples[idx++] = 0;
            }
            for (int i = 0; i < gapSamples; i++)
                samples[idx++] = 0;

            using var ms = new MemoryStream();
            using (var w = new BinaryWriter(ms))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + samples.Length * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                w.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);                 // fmt chunk size
                w.Write((short)1);           // PCM
                w.Write((short)1);           // mono
                w.Write(sampleRate);
                w.Write(sampleRate * 2);     // byte rate
                w.Write((short)2);           // block align
                w.Write((short)16);          // bits per sample
                w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                w.Write(samples.Length * 2);
                foreach (var s in samples)
                    w.Write(s);
            }
            return ms.ToArray();
        }
    }
}