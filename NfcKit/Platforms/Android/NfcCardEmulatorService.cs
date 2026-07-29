using Android.App;
using Android.Nfc.CardEmulators;
using Android.OS;
using NfcKit.Internal;

namespace NfcKit;

/// <summary>
/// Servizio HCE (Host Card Emulation) Android: fa comportare questo telefono come una
/// carta NFC "Tag Type 4" che risponde con un singolo record NDEF Text contenente l'ID
/// fornito da <see cref="DataProvider"/>.
///
/// Disponibile solo su Android: Apple non consente l'emulazione HCE a terze parti su iOS.
///
/// Android istanzia questa classe da solo (tramite l'attributo [Service] + intent-filter,
/// generati automaticamente in AndroidManifest dagli attributi qui sotto), quindi non può
/// essere costruita/iniettata tramite il container DI dell'app. Per questo l'ID da
/// trasmettere viene letto da una proprietà statica che l'app deve impostare una volta
/// all'avvio: vedi il README per l'esempio in MauiProgram.cs/MainActivity.
/// </summary>
[Service(Exported = true, Permission = "android.permission.BIND_NFC_SERVICE")]
[IntentFilter(new[] { "android.nfc.cardemulation.action.HOST_APDU_SERVICE" },
    Categories = new[] { "android.intent.category.DEFAULT" })]
[MetaData("android.nfc.cardemulation.host_apdu_service", Resource = "@xml/apduservice")]
public class NfcCardEmulatorService : HostApduService
{
    /// <summary>
    /// L'app deve impostare questa proprietà una volta all'avvio (es. subito dopo aver
    /// creato il MauiApp), così il servizio sa quale ID trasmettere senza che la libreria
    /// debba conoscere dove/come l'app lo conserva (Preferences, database, ecc.).
    /// </summary>
    public static ICardEmulationDataProvider? DataProvider { get; set; }

    private static readonly byte[] CcFile =
    {
        0x00, 0x0F, // CC length (15 byte)
        0x20,       // Mapping Version 2.0
        0x00, 0x54, // Max MLe
        0x00, 0x54, // Max MLc
        0x04, 0x06, // NDEF File Control TLV (T=04, L=06)
        0xE1, 0x04, // NDEF File Identifier
        0x04, 0x00, // Max NDEF File Size (1024 byte)
        0x00,       // Read access (libero)
        0xFF        // Write access (solo lettura)
    };

    private enum SelectedFile { None, Cc, Ndef }
    private SelectedFile _currentFile = SelectedFile.None;

    public override void OnDeactivated(DeactivationReason reason) => _currentFile = SelectedFile.None;

    public override byte[] ProcessCommandApdu(byte[]? commandApdu, Bundle? extras)
    {
        if (commandApdu == null) return NfcProtocol.StatusFileNotFound;

        if (Matches(commandApdu, NfcProtocol.SelectAid)) { _currentFile = SelectedFile.None; return NfcProtocol.StatusSuccess; }
        if (Matches(commandApdu, NfcProtocol.SelectCc)) { _currentFile = SelectedFile.Cc; return NfcProtocol.StatusSuccess; }
        if (Matches(commandApdu, NfcProtocol.SelectNdef)) { _currentFile = SelectedFile.Ndef; return NfcProtocol.StatusSuccess; }

        // READ BINARY: comincia con 00 B0
        if (commandApdu.Length >= 2 && commandApdu[0] == 0x00 && commandApdu[1] == 0xB0)
        {
            int offset = ((commandApdu[2] & 0xFF) << 8) | (commandApdu[3] & 0xFF);
            int length = commandApdu.Length > 4 ? commandApdu[4] & 0xFF : 0;

            return _currentFile switch
            {
                SelectedFile.Cc => SubArray(CcFile, offset, length),
                SelectedFile.Ndef => SubArray(BuildNdefFile(), offset, length),
                _ => NfcProtocol.StatusFileNotFound
            };
        }

        return NfcProtocol.StatusFileNotFound;
    }

    private static byte[] BuildNdefFile()
    {
        string activeId = DataProvider?.GetActiveCardId() ?? "";
        byte[] record = NdefTextCodec.Encode(activeId);

        byte[] file = new byte[record.Length + 2];
        file[0] = (byte)((record.Length >> 8) & 0xFF);
        file[1] = (byte)(record.Length & 0xFF);
        Array.Copy(record, 0, file, 2, record.Length);
        return file;
    }

    private static bool Matches(byte[] a, byte[] b)
    {
        if (a.Length < b.Length) return false;
        for (int i = 0; i < b.Length; i++)
            if (a[i] != b[i]) return false;
        return true;
    }

    private static byte[] SubArray(byte[] source, int offset, int length)
    {
        if (offset >= source.Length) return NfcProtocol.StatusSuccess;

        int remaining = source.Length - offset;
        int actualLength = (length == 0 || length > remaining) ? remaining : length;

        byte[] result = new byte[actualLength + 2];
        Array.Copy(source, offset, result, 0, actualLength);
        result[actualLength] = NfcProtocol.StatusSuccess[0];
        result[actualLength + 1] = NfcProtocol.StatusSuccess[1];
        return result;
    }
}
