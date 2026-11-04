using Android.Media;
using AndroidApp = Android.App.Application;

namespace calvarina.Services.Audio;

/// <summary>
/// Suoni nativi Android (indipendenti dalle regole di autoplay del WebView).
/// I fischi sono MediaPlayer già preparati in anticipo: all'istante esatto basta Start(),
/// che parte praticamente senza ritardo. Bip e allarmi sono toni di sistema (ToneGenerator).
/// </summary>
public sealed class AndroidSoundPlayer : ISoundPlayer
{
    private readonly object _lock = new();
    private MediaPlayer? _startWhistle;
    private MediaPlayer? _endWhistle;
    private ToneGenerator? _tones;
    private string? _flagWavPath;
    private string? _alarmWavPath;

    public void PrepareWhistles()
    {
        lock (_lock)
        {
            _startWhistle ??= MediaPlayer.Create(AndroidApp.Context, Resource.Raw.fischio_inizio_partita);
            _endWhistle ??= MediaPlayer.Create(AndroidApp.Context, Resource.Raw.triplice_fischio_fine_partita);
        }
    }

    public void PlayStartWhistle() => PlayPrepared(ref _startWhistle, Resource.Raw.fischio_inizio_partita);
    public void PlayEndWhistle() => PlayPrepared(ref _endWhistle, Resource.Raw.triplice_fischio_fine_partita);

    public void PlayShot() => PlayOnce(Resource.Raw.singolo_colpo_ak);

    public void PlayFlagCaptured() => PlayFile(() => _flagWavPath ??= FlagChime.EnsureFile(AndroidApp.Context));

    public void PlayAlarm() => PlayFile(() => _alarmWavPath ??= AlarmSiren.EnsureFile(AndroidApp.Context));

    /// <summary>Suona un file generato dall'app (creato alla prima richiesta).</summary>
    private static void PlayFile(Func<string> path)
    {
        try
        {
            var mp = new MediaPlayer();
            mp.SetDataSource(path());
            mp.Prepare();
            mp.Completion += (s, _) => (s as MediaPlayer)?.Release();
            mp.Start();
        }
        catch (Exception) { /* un suono non deve mai interrompere il gioco */ }
    }

    public void PlayBeep() => Tone(global::Android.Media.Tone.PropBeep, 150);
    public void PlaySuccess() => Tone(global::Android.Media.Tone.PropAck, 200);
    public void PlayError() => Tone(global::Android.Media.Tone.PropNack, 300);

    private void PlayPrepared(ref MediaPlayer? player, int resourceId)
    {
        try
        {
            lock (_lock)
            {
                player ??= MediaPlayer.Create(AndroidApp.Context, resourceId);
                if (player == null) return;
                if (player.IsPlaying) player.Pause();
                player.SeekTo(0);
                player.Start();
            }
        }
        catch (Exception)
        {
            lock (_lock)
            {
                player?.Release();
                player = null;
            }
            PlayOnce(resourceId);
        }
    }

    private static void PlayOnce(int resourceId)
    {
        try
        {
            var mp = MediaPlayer.Create(AndroidApp.Context, resourceId);
            if (mp == null) return;
            mp.Completion += (s, _) => (s as MediaPlayer)?.Release();
            mp.Start();
        }
        catch (Exception) { }
    }

    private void Tone(Tone tone, int durationMs)
    {
        try
        {
            _tones ??= new ToneGenerator(global::Android.Media.Stream.Music, 90);
            _tones.StartTone(tone, durationMs);
        }
        catch (Exception) { }
    }
}
