using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Nfc;
using Android.OS;
using Android.Util;
using NfcKit;
using Java.Lang;

namespace calvarina
{
    [Activity(Theme = "@style/Maui.MainTheme", Exported = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    [IntentFilter(new[] { NfcAdapter.ActionTechDiscovered, NfcAdapter.ActionTagDiscovered, NfcAdapter.ActionNdefDiscovered },
        Categories = new[] { Intent.CategoryDefault })]
    [MetaData("android.nfc.action.TECH_DISCOVERED", Resource = "@xml/nfc_tech_filter")]
    public class MainActivity : MauiAppCompatActivity
    {
        private const string Tag = "CalvarinaMainActivity";

        protected override void OnCreate(Bundle? savedInstanceState)
        {
#if DEBUG
            Log.Debug(Tag, "OnCreate");
#endif
            base.OnCreate(savedInstanceState);

#if ANDROID
            NfcCardEmulatorService.DataProvider =
                IPlatformApplication.Current?.Services.GetService<ICardEmulationDataProvider>();
#endif
        }

        protected override void OnResume()
        {
#if DEBUG
            Log.Debug(Tag, "OnResume - Starting NFC");
#endif
            base.OnResume();
            var nfc = IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService;
            nfc?.Init(this);
            nfc?.StartListening();
#if DEBUG
            Log.Debug(Tag, "OnResume - NFC started");
#endif
        }

        protected override void OnPause()
        {
#if DEBUG
            Log.Debug(Tag, "OnPause - Stopping NFC");
#endif
            base.OnPause();
            (IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService)?.StopListening();
        }

        protected override void OnNewIntent(Intent? intent)
        {
#if DEBUG
            Log.Debug(Tag, $"OnNewIntent: action={intent?.Action}");
#endif
            base.OnNewIntent(intent);
            if (intent != null)
                (IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService)?.HandleIntent(intent);
        }
    }
}
