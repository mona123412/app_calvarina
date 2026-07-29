# NfcKit

Libreria .NET MAUI autonoma per leggere tag NFC (carte fisiche o telefoni in
emulazione HCE) e, su Android, emulare una carta NFC. Estratta e pulita dal
progetto originale, pensata per essere referenziata da qualsiasi app MAUI.

## Cosa contiene

- `INfcService` / `NfcTagEventArgs` — interfaccia pubblica, uguale su tutte le piattaforme.
- `ICardEmulationDataProvider` — interfaccia che l'app implementa per dire alla libreria
  quale ID trasmettere quando emula una carta (solo Android).
- `Platforms/Android/NfcService.cs` — lettura nativa (foreground dispatch + APDU/NDEF).
- `Platforms/Android/NfcCardEmulatorService.cs` — emulazione HCE.
- `Platforms/iOS/NfcService.cs` — lettura nativa CoreNFC (stesso protocollo APDU di Android).
- `Internal/NfcProtocol.cs`, `Internal/NdefTextCodec.cs` — protocollo e codec condivisi,
  usati sia dal lettore Android, sia dal lettore iOS, sia dall'emulatore Android.

## 1. Aggiungere la libreria al progetto principale

Per ora come **Project Reference** (più comodo durante lo sviluppo):

```xml
<ItemGroup>
  <ProjectReference Include="..\NfcKit\NfcKit.csproj" />
</ItemGroup>
```

Quando sarà stabile, puoi pacchettizzarla con `dotnet pack` e usarla come NuGet locale.

## 2. Registrazione in MauiProgram.cs

```csharp
using NfcKit;
#if ANDROID
using AndroidNfc = NfcKit.NfcService;
#elif IOS
using IosNfc = NfcKit.NfcService;
#endif

#if ANDROID
builder.Services.AddSingleton<INfcService, AndroidNfc>();
#elif IOS
builder.Services.AddSingleton<INfcService, IosNfc>();
#endif
```

(Il namespace `NfcKit.NfcService` esiste sia in Platforms/Android che Platforms/iOS:
sono due classi diverse compilate solo per il proprio target framework, come nel progetto originale.)

## 3. Collegamento Android — MainActivity

Solo su Android serve un po' di "collante" nella MainActivity (la libreria non può
gestire da sola il ciclo di vita dell'Activity). Sostituisce il vecchio hack manuale
nell'AndroidManifest.xml: qui basta un attributo C#.

```csharp
using Android.Content;
using Android.Nfc;
using NfcKit;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true)]
[IntentFilter(new[] { NfcAdapter.ActionTechDiscovered, NfcAdapter.ActionTagDiscovered },
    Categories = new[] { Intent.CategoryDefault })]
[MetaData("android.nfc.action.TECH_DISCOVERED", Resource = "@xml/nfc_tech_filter")]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnResume()
    {
        base.OnResume();
        var nfc = IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService;
        nfc?.Init(this);
        nfc?.StartListening();
    }

    protected override void OnPause()
    {
        base.OnPause();
        (IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService)?.StopListening();
    }

    protected override void OnNewIntent(Intent intent)
    {
        base.OnNewIntent(intent);
        (IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService)?.HandleIntent(intent);
    }
}
```

Su **iOS non serve nulla di equivalente**: `NfcKit.NfcService` per iOS è autonomo
(CoreNFC non passa per OnNewIntent/AppDelegate).

## 4. Collegamento per l'emulazione carta (solo Android)

Implementa `ICardEmulationDataProvider` nell'app, ad es. appoggiandoti al tuo
`SettingsService` esistente:

```csharp
public class AppCardEmulationDataProvider : ICardEmulationDataProvider
{
    private readonly SettingsService _settings;
    public AppCardEmulationDataProvider(SettingsService settings) => _settings = settings;
    public string? GetActiveCardId() => _settings.ActiveCardId;
}
```

E collegalo una volta all'avvio (es. in MainActivity.OnCreate, dopo aver costruito il MauiApp):

```csharp
#if ANDROID
NfcCardEmulatorService.DataProvider =
    IPlatformApplication.Current!.Services.GetRequiredService<ICardEmulationDataProvider>();
#endif
```

(e registra `builder.Services.AddSingleton<ICardEmulationDataProvider, AppCardEmulationDataProvider>();`
in MauiProgram.cs)

## 5. Configurazione iOS richiesta nel progetto APP (non nella libreria)

**Entitlements.plist:**
```xml
<key>com.apple.developer.nfc.readersession.formats</key>
<array>
    <string>NDEF</string>
    <string>TAG</string>
</array>
```

**Info.plist** — questa chiave mancava nel progetto originale, è obbligatoria:
```xml
<key>NFCReaderUsageDescription</key>
<string>Serve per leggere carte e telefoni NFC durante il gioco.</string>
```

## Cosa NON è (più) incluso rispetto al progetto originale

- Nessuna dipendenza da `Microsoft.Maui.Storage.Preferences` o da chiavi specifiche
  dell'app: tutto passa per `ICardEmulationDataProvider`.
- Nessun nome di package fisso (`com.companyname.mauiapp4...`) nell'attributo `[Service]`:
  ora si genera automaticamente, quindi la libreria è davvero riusabile in app diverse.
- Il plugin `Shaunebu.MAUI.NFC` non serve più: iOS ha codice nativo CoreNFC scritto
  apposta, con lo stesso protocollo APDU di Android (vedi nota sotto).

## Nota importante su iOS

Il file `Platforms/iOS/NfcService.cs` è stato scritto sulla base della API CoreNFC reale,
ma **non è stato compilato/testato** in questo passaggio (l'ambiente di sviluppo usato qui
non ha Xcode/toolchain iOS). Il punto più probabile da dover ritoccare con l'IntelliSense
alla prima build è la firma esatta di `NFCIso7816Tag.SendCommand` (tipi di `sw1`/`sw2`).
Testalo su un iPhone fisico (l'NFC non funziona sul simulatore) leggendo un Android
in modalità "Emulate" prima di fidarti del resto.
