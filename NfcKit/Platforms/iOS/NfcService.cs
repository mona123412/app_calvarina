using CoreFoundation;
using CoreNFC;
using Foundation;
using NfcKit.Internal;

namespace NfcKit;

public class NfcService : NSObject, INfcService, INFCTagReaderSessionDelegate
{
    private NFCTagReaderSession? _session;

    public event EventHandler<NfcTagEventArgs>? TagDetected;

    public bool IsAvailable => NFCTagReaderSession.ReadingAvailable;
    public bool IsListening { get; private set; }

    public void StartListening()
    {
        if (IsListening) return;
        _session = new NFCTagReaderSession(NFCPollingOption.Iso14443, this, DispatchQueue.MainQueue);
        _session.AlertMessage = "Avvicina un telefono o una carta NFC";
        _session.BeginSession();
        IsListening = true;
    }

    public void StopListening()
    {
        _session?.InvalidateSession();
        _session = null;
        IsListening = false;
    }

    public void OpenNfcSettings() { /* no-op su iOS */ }

    [Export("tagReaderSessionDidBecomeActive:")]
    public void DidBecomeActive(NFCTagReaderSession session) { }

    [Export("tagReaderSession:didInvalidateWithError:")]
    public void DidInvalidateWithError(NFCTagReaderSession session, NSError error)
    {
        IsListening = false;
    }

    [Export("tagReaderSession:didDetectTags:")]
    public void DidDetectTags(NFCTagReaderSession session, INFCTag[] tags)
    {
        var tag = tags.FirstOrDefault();
        if (tag == null) return;

        // FIX 1: ConnectToTag -> ConnectTo
        session.ConnectTo(tag, async error =>
        {
            if (error != null) return;

            string? text = tag.Type == NFCTagType.Iso7816Compatible
                ? await TryReadAsEmulatedCardAsync(tag)
                : null;

            text ??= await TryReadAsPhysicalNdefAsync(tag);

            if (!string.IsNullOrEmpty(text))
                TagDetected?.Invoke(this, new NfcTagEventArgs { Uid = text.Trim().ToUpperInvariant() });

            try { session.RestartPolling(); } catch { }
        });
    }

    private static Task<string?> TryReadAsEmulatedCardAsync(INFCTag tag)
    {
        // FIX 2: GetNFCIso7816Tag() -> cast diretto
        if (tag is not INFCIso7816Tag iso7816) return Task.FromResult<string?>(null);

        var tcs = new TaskCompletionSource<string?>();

        SendApdu(iso7816, NfcProtocol.SelectAid, ok1 =>
        {
            if (!ok1) { tcs.TrySetResult(null); return; }

            SendApdu(iso7816, NfcProtocol.SelectNdef, ok2 =>
            {
                if (!ok2) { tcs.TrySetResult(null); return; }

                SendApdu(iso7816, NfcProtocol.ReadBinary(0, 2), (ok3, lenResponse) =>
                {
                    if (!ok3 || lenResponse == null || lenResponse.Length < 2) { tcs.TrySetResult(null); return; }

                    int ndefLength = ((lenResponse[0] & 0xFF) << 8) | (lenResponse[1] & 0xFF);

                    SendApdu(iso7816, NfcProtocol.ReadBinary(2, ndefLength), (ok4, payload) =>
                    {
                        var text = ok4 ? NdefTextCodec.TryDecodeFromRawRecord(payload, ndefLength) : null;
                        tcs.TrySetResult(text);
                    });
                });
            });
        });

        return tcs.Task;
    }

    private static void SendApdu(INFCIso7816Tag tag, byte[] apdu, Action<bool> onResult) =>
        SendApdu(tag, apdu, (ok, _) => onResult(ok));

    private static void SendApdu(INFCIso7816Tag tag, byte[] apdu, Action<bool, byte[]?> onResult)
    {
        // FIX 3: wrappare i byte in NFCIso7816Apdu invece di NSData raw
        var apduObj = new NFCIso7816Apdu(NSData.FromArray(apdu));
        tag.SendCommand(apduObj, (NSData response, byte sw1, byte sw2, NSError? error) =>
        {
            if (error != null) { onResult(false, null); return; }
            bool ok = sw1 == 0x90 && sw2 == 0x00;
            onResult(ok, response?.ToArray());
        });
    }

    private static Task<string?> TryReadAsPhysicalNdefAsync(INFCTag tag)
    {
        if (tag is not INFCNdefTag ndefTag) return Task.FromResult<string?>(null);

        var tcs = new TaskCompletionSource<string?>();

        ndefTag.ReadNdef((NFCNdefMessage? message, NSError? error) =>
        {
            var record = message?.Records?.FirstOrDefault();
            var text = record != null
                ? NdefTextCodec.TryDecodeFromTypeAndPayload(record.Type?.ToArray(), record.Payload?.ToArray())
                : null;
            tcs.TrySetResult(text);
        });

        return tcs.Task;
    }
}