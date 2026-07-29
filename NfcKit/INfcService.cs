namespace NfcKit;

/// <summary>
/// Servizio per leggere tag NFC (carte fisiche o telefoni in emulazione HCE)
/// in modo uniforme su Android e iOS.
///
/// Su Android l'istanza concreta va collegata alla MainActivity dell'app
/// (vedi <c>NfcKit.NfcService.Init</c>, <c>HandleIntent</c> nel README).
/// Su iOS non serve alcun collegamento: la sessione CoreNFC è autonoma.
/// </summary>
public interface INfcService
{
    /// <summary>True se l'hardware NFC è presente e (su Android) attivo sul dispositivo.</summary>
    bool IsAvailable { get; }

    /// <summary>True se il servizio è attualmente in ascolto di tag NFC.</summary>
    bool IsListening { get; }

    /// <summary>Inizia ad ascoltare i tag NFC in arrivo.</summary>
    void StartListening();

    /// <summary>Interrompe l'ascolto dei tag NFC.</summary>
    void StopListening();

    /// <summary>Apre le impostazioni NFC di sistema. No-op su iOS (non esiste un equivalente).</summary>
    void OpenNfcSettings();

    /// <summary>Sollevato quando viene rilevato un tag NFC (carta fisica o telefono in emulazione HCE).</summary>
    event EventHandler<NfcTagEventArgs>? TagDetected;
}
