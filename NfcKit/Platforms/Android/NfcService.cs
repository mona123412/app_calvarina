using Android.App;
using Android.Content;
using Android.Nfc;
using Android.Nfc.Tech;
using Android.Util;
using NfcKit.Internal;

namespace NfcKit;

/// <summary>
/// Implementazione Android di <see cref="INfcService"/>.
///
/// Usa il "foreground dispatch" di <see cref="NfcAdapter"/> per intercettare i tag NFC mentre
/// l'app è in primo piano. Quando rileva un tag, prova prima a leggerlo come ISO-DEP
/// (un telefono in emulazione HCE che risponde al nostro protocollo APDU), poi come tag
/// NDEF fisico standard (una vera carta NFC).
///
/// IMPORTANTE: a differenza di iOS, su Android questa classe non è autonoma: va collegata
/// al ciclo di vita della MainActivity dell'app (3 chiamate, vedi README):
///   - Init(this) + StartListening() in OnResume
///   - StopListening() in OnPause
///   - HandleIntent(intent) in OnNewIntent
/// </summary>
public class NfcService : INfcService
{
    private NfcAdapter? _adapter;
    private Activity? _activity;

    public event EventHandler<NfcTagEventArgs>? TagDetected;

    public bool IsAvailable => _adapter?.IsEnabled == true;
    public bool IsListening { get; private set; }

    /// <summary>Va chiamato dalla MainActivity (tipicamente in OnResume) per collegare il servizio.</summary>
    public void Init(Activity activity)
    {
        _activity = activity;
        _adapter = NfcAdapter.GetDefaultAdapter(activity);
    }

    public void StartListening()
    {
        if (_activity == null || _adapter == null)
        {
            return;
        }

        var intent = new Intent(_activity, _activity.GetType()).AddFlags(ActivityFlags.SingleTop);

        var pendingIntent = PendingIntent.GetActivity(
            _activity, 0, intent, PendingIntentFlags.Mutable);

        _adapter.EnableForegroundDispatch(_activity, pendingIntent, null, null);
        IsListening = true;
#if DEBUG
        Log.Debug("NfcService", "StartListening: foreground dispatch enabled");
#endif
    }

    public void StopListening()
    {
        if (_activity != null)
        {
            _adapter?.DisableForegroundDispatch(_activity);
        }
        IsListening = false;
#if DEBUG
        Log.Debug("NfcService", "StopListening: foreground dispatch disabled");
#endif
    }

    public void OpenNfcSettings()
    {
        if (_activity == null)
        {
            return;
        }

        try
        {
            _activity.StartActivity(new Intent(global::Android.Provider.Settings.ActionNfcSettings));
        }
        catch
        {
            try 
            { 
                _activity.StartActivity(new Intent(global::Android.Provider.Settings.ActionSettings));
            }
            catch 
            { 
                /* nessuna impostazione disponibile da apire */ 
            }
        }
    }

    /// <summary>Va chiamato dalla MainActivity in OnNewIntent, passando l'Intent ricevuto.</summary>
    public void HandleIntent(Intent intent)
    {
#if DEBUG
        Log.Debug("NfcService", $"HandleIntent: action={intent.Action}, hasExtras={intent.Extras != null}");
#endif
        if (intent.Action != NfcAdapter.ActionTechDiscovered &&
            intent.Action != NfcAdapter.ActionTagDiscovered &&
            intent.Action != NfcAdapter.ActionNdefDiscovered)
        {
#if DEBUG
            Log.Debug("NfcService", $"HandleIntent: ignored action={intent.Action}");
#endif
            return;
        }

        var tag = intent.GetParcelableExtra(NfcAdapter.ExtraTag) as Tag;
        if (tag == null)
        {
#if DEBUG
            Log.Debug("NfcService", "HandleIntent: tag is null");
#endif
            return;
        }

#if DEBUG
        var techList = tag.GetTechList();
        Log.Debug("NfcService", $"HandleIntent: tag technologies={string.Join(",", techList)}");
#endif

        var idBytes = tag.GetId();
        // Reverse byte order so UID matches what most readers show (e.g. E0040100872C5EC9)
        if (idBytes != null) Array.Reverse(idBytes);
        var hardwareUid = idBytes != null ? BitConverter.ToString(idBytes).Replace("-", "") : "";

#if DEBUG
        Log.Debug("NfcService", $"HandleIntent: hardwareUid={hardwareUid}");
#endif

        string? decodedText = TryReadAsEmulatedCard(tag) ?? TryReadAsPhysicalNdef(tag);
#if DEBUG
        Log.Debug("NfcService", $"HandleIntent: decodedText={decodedText ?? "null"}");
#endif
        var finalUid = decodedText ?? hardwareUid;

        if (!string.IsNullOrEmpty(finalUid))
        {
#if DEBUG
            Log.Debug("NfcService", $"HandleIntent: firing TagDetected with UID={finalUid}");
#endif
            TagDetected?.Invoke(this, new NfcTagEventArgs { Uid = finalUid.Trim().ToUpperInvariant() });
        }
#if DEBUG
        else
        {
            Log.Debug("NfcService", "HandleIntent: finalUid is empty, not firing event");
        }
#endif
    }

    // PRIORITÀ 1: il tag è un telefono che emula una carta via HCE? Lo interroghiamo via ISO-DEP/APDU.
    private static string? TryReadAsEmulatedCard(Tag tag)
    {
        var isoDep = IsoDep.Get(tag);
        if (isoDep == null) return null;

        try
        {
            isoDep.Connect();

            var response = isoDep.Transceive(NfcProtocol.SelectAid);
            if (!IsSuccess(response))
            {
                return null;
            }

            response = isoDep.Transceive(NfcProtocol.SelectNdef);
            if (!IsSuccess(response))
            {
                return null;
            }

            response = isoDep.Transceive(NfcProtocol.ReadBinary(0, 2));
            if (!IsSuccess(response) || response!.Length < 4)
            {
                return null;
            }

            int ndefLength = ((response[0] & 0xFF) << 8) | (response[1] & 0xFF);

            response = isoDep.Transceive(NfcProtocol.ReadBinary(2, ndefLength));
            if (!IsSuccess(response) || response!.Length < ndefLength + 2)
            {
                return null;
            }

            return NdefTextCodec.TryDecodeFromRawRecord(response, ndefLength);
        }
        catch
        {
            return null; // se l'interrogazione fallisce, proseguiamo col fallback su tag fisico
        }
        finally
        {
            try { isoDep.Close(); } catch { /* ignore */ }
        }
    }

    // PRIORITÀ 2: tag NDEF fisico "normale" (carta vera, non un telefono).
    private static string? TryReadAsPhysicalNdef(Tag tag)
    {
        var ndef = Ndef.Get(tag);
        if (ndef == null) return null;

        try
        {
            ndef.Connect();
            var records = ndef.NdefMessage?.GetRecords();
            if (records == null || records.Length == 0) return null;

            var record = records[0];
            return NdefTextCodec.TryDecodeFromTypeAndPayload(record.GetTypeInfo(), record.GetPayload());
        }
        catch
        {
            return null;
        }
        finally
        {
            try { ndef.Close(); } catch { /* ignore */ }
        }
    }

    private static bool IsSuccess(byte[]? response) =>
        response != null && response.Length >= 2 &&
        response[^2] == NfcProtocol.StatusSuccess[0] && response[^1] == NfcProtocol.StatusSuccess[1];
}
