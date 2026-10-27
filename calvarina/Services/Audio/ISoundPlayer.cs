namespace calvarina.Services.Audio;

/// <summary>Riproduzione suoni della piattaforma (implementata per Android).</summary>
public interface ISoundPlayer
{
    /// <summary>Prepara in anticipo i fischi, così partono senza ritardo all'istante esatto.</summary>
    void PrepareWhistles();
    void PlayStartWhistle();
    void PlayEndWhistle();
    void PlayShot();
    void PlayFlagCaptured();
    void PlayBeep();
    void PlayAlarm();
    void PlaySuccess();
    void PlayError();
}
