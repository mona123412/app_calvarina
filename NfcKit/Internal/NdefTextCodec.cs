using System.Text;

namespace NfcKit.Internal;

/// <summary>
/// Codifica/decodifica di un NDEF "Text Record" (TNF=Well Known, Type='T', formato "short record"),
/// nel formato usato sia dal lettore (per interpretare un tag/carta) sia dall'emulatore HCE
/// (per costruire la risposta). Logica pura: nessuna dipendenza Android/iOS, così è condivisa
/// da entrambe le piattaforme senza duplicazione.
/// </summary>
public static class NdefTextCodec
{
    /// <summary>Costruisce il record NDEF di tipo Text (lingua "en" di default) con il testo indicato.</summary>
    public static byte[] Encode(string text, string lang = "en")
    {
        byte[] langBytes = Encoding.UTF8.GetBytes(lang);
        byte[] textBytes = Encoding.UTF8.GetBytes(text);
        int payloadLen = 1 + langBytes.Length + textBytes.Length;

        byte[] record = new byte[4 + payloadLen];
        record[0] = 0xD1; // MB=1, ME=1, SR=1, TNF=1 (Well Known)
        record[1] = 0x01; // Type Length = 1
        record[2] = (byte)payloadLen;
        record[3] = 0x54; // Type = 'T'
        record[4] = (byte)langBytes.Length; // status byte: lunghezza codice lingua
        Array.Copy(langBytes, 0, record, 5, langBytes.Length);
        Array.Copy(textBytes, 0, record, 5 + langBytes.Length, textBytes.Length);
        return record;
    }

    /// <summary>
    /// Decodifica un record NDEF Text a partire da type+payload separati
    /// (come restituiti da Android <c>NdefRecord.GetTypeInfo()</c>/<c>GetPayload()</c>,
    /// o dal record NDEF letto da CoreNFC su iOS). Ritorna null se non è un record Text valido.
    /// </summary>
    public static string? TryDecodeFromTypeAndPayload(byte[]? type, byte[]? payload)
    {
        if (type == null || type.Length != 1 || type[0] != 0x54) return null;
        if (payload == null || payload.Length == 0) return null;

        int statusByte = payload[0];
        int langLen = statusByte & 0x3F;
        if (1 + langLen >= payload.Length) return null;

        int textLen = payload.Length - 1 - langLen;
        if (textLen <= 0) return null;

        return Encoding.UTF8.GetString(payload, 1 + langLen, textLen);
    }

    /// <summary>
    /// Decodifica un record NDEF Text a partire dal blocco grezzo "short record" completo
    /// (4 byte di header + payload), come quello letto via APDU SELECT NDEF + READ BINARY
    /// sia su Android (IsoDep) che su iOS (NFCISO7816Tag).
    /// </summary>
    public static string? TryDecodeFromRawRecord(byte[]? record, int ndefLength)
    {
        if (record == null || record.Length < 5) return null;
        if (record[0] != 0xD1 || record[1] != 0x01 || record[3] != 0x54) return null;

        int statusByte = record[4];
        int langLen = statusByte & 0x3F;
        if (5 + langLen >= record.Length) return null;

        int textLen = ndefLength - 5 - langLen;
        if (textLen <= 0 || 5 + langLen + textLen > record.Length) return null;

        return Encoding.UTF8.GetString(record, 5 + langLen, textLen);
    }
}
