namespace NfcKit;

/// <summary>
/// Implementata dall'app che usa NfcKit, per fornire alla libreria l'ID che il telefono
/// deve trasmettere quando emula una carta NFC (HCE, solo Android).
///
/// La libreria non deve sapere come/dove l'app salva questo dato (Preferences,
/// database, servizio remoto...): per questo non legge mai direttamente
/// "Microsoft.Maui.Storage.Preferences" o simili, ma chiede sempre a questa interfaccia.
/// </summary>
public interface ICardEmulationDataProvider
{
    /// <summary>
    /// L'ID corrente da trasmettere come carta emulata, oppure null/stringa vuota
    /// se l'emulazione non è attualmente attiva.
    /// </summary>
    string? GetActiveCardId();
}
