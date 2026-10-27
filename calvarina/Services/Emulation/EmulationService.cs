using System.Security.Cryptography;
using calvarina.Services.Platform;
using calvarina.Services.Settings;
using NfcKit;

namespace calvarina.Services.Emulation;

/// <summary>
/// Il telefono come carta NFC. L'identificativo è fisso per questo telefono e lo stato
/// (attiva/non attiva) è salvato: se Android riavvia il processo per rispondere a un lettore,
/// l'emulazione continua a funzionare.
/// </summary>
public sealed class EmulationService : ICardEmulationDataProvider
{
    private const string LegacyIdKey = "emulator_fixed_id";
    private readonly AppPreferences _preferences;
    private readonly IDeviceControl _device;

    public EmulationService(AppPreferences preferences, IDeviceControl device)
    {
        _preferences = preferences;
        _device = device;
    }

    public event Action? Changed;

    public bool IsActive => _preferences.EmulationActive;

    public string CardId
    {
        get
        {
            var id = _preferences.EmulatedCardId;
            if (!string.IsNullOrEmpty(id)) return id;

            // Recupera l'ID della versione precedente dell'app, così le carte già registrate restano valide.
            id = Preferences.Default.Get(LegacyIdKey, "");
            if (string.IsNullOrEmpty(id)) id = "CALV-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4));
            _preferences.EmulatedCardId = id.ToUpperInvariant();
            return _preferences.EmulatedCardId;
        }
    }

    public string? GetActiveCardId() => IsActive ? CardId : null;

    public async Task StartAsync()
    {
        _preferences.EmulationActive = true;
        await _device.StartEmulationKeepAliveAsync();
        Changed?.Invoke();
    }

    public void Stop()
    {
        _preferences.EmulationActive = false;
        _device.StopEmulationKeepAlive();
        Changed?.Invoke();
    }
}
