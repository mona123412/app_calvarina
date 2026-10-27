# NfcKit

Libreria Android dell'app Calvarina per:

- **leggere** carte NFC fisiche e telefoni in emulazione (`INfcService`, `Platforms/Android/NfcService.cs`);
- **emulare** una carta NFC con il telefono (HCE, `Platforms/Android/NfcCardEmulatorService.cs`).

Il protocollo (AID, comandi APDU, record NDEF Text, formato dell'UID) non sta qui ma in
`calvarina_server/src/Calvarina.Nfc.Protocol`, condiviso con il lettore USB del server:
così la stessa carta produce lo stesso identificativo su qualunque dispositivo.

## Identificativo di una carta

1. telefono in emulazione → il testo che sta emulando;
2. carta con un record NDEF di testo → quel testo;
3. altrimenti → UID hardware (byte invertiti, esadecimale maiuscolo).

## Collegamento alla MainActivity

`NfcService` usa il *foreground dispatch*, quindi va collegato al ciclo di vita dell'activity:

```csharp
protected override void OnResume()  { base.OnResume(); nfc.Init(this); nfc.StartListening(); }
protected override void OnPause()   { base.OnPause();  nfc.StopListening(); }
protected override void OnNewIntent(Intent? intent) { base.OnNewIntent(intent); if (intent != null) nfc.HandleIntent(intent); }
```

## Emulazione

Android crea da solo `NfcCardEmulatorService`, quindi l'ID da trasmettere si fornisce impostando
`NfcCardEmulatorService.DataProvider` (un `ICardEmulationDataProvider`) all'avvio del processo
(nell'app: `MainApplication.OnCreate`), così funziona anche quando l'app è in background.
