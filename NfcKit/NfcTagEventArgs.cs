namespace NfcKit;

/// <summary>
/// Dati del tag NFC rilevato.
/// </summary>
public class NfcTagEventArgs : EventArgs
{
    /// <summary>
    /// Identificativo del tag: se il tag espone un record NDEF di testo
    /// (es. un telefono in emulazione HCE, o una carta fisica con un ID scritto come testo)
    /// contiene quel testo; altrimenti è l'UID hardware del tag fisico, in esadecimale maiuscolo.
    /// </summary>
    public string? Uid { get; set; }
}
