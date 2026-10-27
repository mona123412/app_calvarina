namespace calvarina.Services.Platform;

/// <summary>Funzioni del telefono che dipendono da Android.</summary>
public interface IDeviceControl
{
    /// <summary>Chiude davvero l'app (l'unico modo per uscire è il pulsante apposito).</summary>
    void ExitApp();

    /// <summary>Tiene vivo il processo e lo schermo acceso mentre il telefono fa da carta NFC.</summary>
    Task StartEmulationKeepAliveAsync();
    void StopEmulationKeepAlive();

    bool HasNfcHardware { get; }
    bool HasCardEmulation { get; }
    void OpenNfcSettings();
}
