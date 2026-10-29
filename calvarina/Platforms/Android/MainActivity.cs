using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using calvarina.Platforms.Android.Device;
using NfcKit;

namespace calvarina;

/// <summary>
/// Activity principale. Durante tutto l'uso dell'app:
///  - lo schermo resta sempre acceso;
///  - indietro (tasto o gesto) non fa nulla;
///  - l'app viene "fissata" (blocco app di Android) così non si esce con home/app recenti;
///  - le barre di sistema sono nascoste.
/// Si esce solo con il pulsante "Esci" della home.
/// </summary>
[Activity(
    Theme = "@style/Maui.MainTheme.NoActionBar",
    Exported = false,
    LaunchMode = LaunchMode.SingleTop,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    private NfcService? Nfc => IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcService;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        OnBackPressedDispatcher.AddCallback(this, new BackBlocker());
        SystemBars.Hide(this);
    }

    protected override void OnResume()
    {
        base.OnResume();
        SystemBars.Hide(this);
        KioskMode.Enter(this);
        var nfc = Nfc;
        nfc?.Init(this);
        nfc?.StartListening();
    }

    protected override void OnPause()
    {
        base.OnPause();
        Nfc?.StopListening();
    }

    protected override void OnStop()
    {
        base.OnStop();
        KioskMode.Left();
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent != null) Nfc?.HandleIntent(intent);
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus) SystemBars.Hide(this);
    }

    public override bool OnKeyDown(Keycode keyCode, KeyEvent? e) =>
        keyCode == Keycode.Back || base.OnKeyDown(keyCode, e);
}
