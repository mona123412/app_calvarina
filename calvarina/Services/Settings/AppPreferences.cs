namespace calvarina.Services.Settings;

/// <summary>
/// Tutto ciò che l'app ricorda tra un avvio e l'altro. Il file di preferenze ha un nome fisso
/// (<see cref="SharedName"/>) così lo splash nativo può leggere l'impostazione dei suoni
/// prima che MAUI sia avviato.
/// </summary>
public sealed class AppPreferences
{
    public const string SharedName = "calvarina";
    public const string SoundEnabledKey = "SoundEnabled";

    private static IPreferences P => Preferences.Default;

    public bool SoundEnabled
    {
        get => P.Get(SoundEnabledKey, true, SharedName);
        set => P.Set(SoundEnabledKey, value, SharedName);
    }

    public string LastServerAddress
    {
        get => P.Get(nameof(LastServerAddress), "", SharedName);
        set => P.Set(nameof(LastServerAddress), value, SharedName);
    }

    public string LastDeviceName
    {
        get => P.Get(nameof(LastDeviceName), "", SharedName);
        set => P.Set(nameof(LastDeviceName), value, SharedName);
    }

    public string LastTeamName
    {
        get => P.Get(nameof(LastTeamName), "", SharedName);
        set => P.Set(nameof(LastTeamName), value, SharedName);
    }

    /// <summary>Gettone per riprendere il proprio posto nel server dopo un riavvio dell'app.</summary>
    public string ResumeToken
    {
        get => P.Get(nameof(ResumeToken), "", SharedName);
        set => P.Set(nameof(ResumeToken), value, SharedName);
    }

    public string ResumeServer
    {
        get => P.Get(nameof(ResumeServer), "", SharedName);
        set => P.Set(nameof(ResumeServer), value, SharedName);
    }

    public string EmulatedCardId
    {
        get => P.Get(nameof(EmulatedCardId), "", SharedName);
        set => P.Set(nameof(EmulatedCardId), value, SharedName);
    }

    public bool EmulationActive
    {
        get => P.Get(nameof(EmulationActive), false, SharedName);
        set => P.Set(nameof(EmulationActive), value, SharedName);
    }

    public string GetJson(string key) => P.Get(key, "", SharedName);
    public void SetJson(string key, string json) => P.Set(key, json, SharedName);
}
