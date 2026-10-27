using calvarina.Services.Settings;

namespace calvarina.Services.Audio;

/// <summary>
/// Unico punto da cui l'app fa suoni. Se i suoni sono spenti nelle impostazioni tace tutto,
/// TRANNE i fischi di inizio e fine partita, che servono sempre.
/// </summary>
public sealed class SoundService
{
    private readonly ISoundPlayer _player;
    private readonly AppPreferences _preferences;

    public SoundService(ISoundPlayer player, AppPreferences preferences)
    {
        _player = player;
        _preferences = preferences;
    }

    public bool Enabled
    {
        get => _preferences.SoundEnabled;
        set => _preferences.SoundEnabled = value;
    }

    // Sempre attivi
    public void PrepareWhistles() => _player.PrepareWhistles();
    public void GameStart() => _player.PlayStartWhistle();
    public void GameEnd() => _player.PlayEndWhistle();

    // Disattivabili
    public void Shot() { if (Enabled) _player.PlayShot(); }
    public void FlagCaptured() { if (Enabled) _player.PlayFlagCaptured(); }
    public void Beep() { if (Enabled) _player.PlayBeep(); }
    public void Alarm() { if (Enabled) _player.PlayAlarm(); }
    public void Success() { if (Enabled) _player.PlaySuccess(); }
    public void Error() { if (Enabled) _player.PlayError(); }
}
