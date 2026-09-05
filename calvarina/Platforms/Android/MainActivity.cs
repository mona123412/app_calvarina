using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Nfc;
using Android.OS;
using NfcKit;

namespace calvarina
{
    [Activity(Theme = "@style/Maui.MainTheme", Exported = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    [IntentFilter(new[] { NfcAdapter.ActionTechDiscovered, NfcAdapter.ActionTagDiscovered, NfcAdapter.ActionNdefDiscovered },
        Categories = new[] { Intent.CategoryDefault })]
    [MetaData("android.nfc.action.TECH_DISCOVERED", Resource = "@xml/nfc_tech_filter")]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);

#if ANDROID
            NfcCardEmulatorService.DataProvider =
                IPlatformApplication.Current?.Services.GetService<ICardEmulationDataProvider>();
#endif
        }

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

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            if (intent != null)
                (IPlatformApplication.Current?.Services.GetService<INfcService>() as NfcKit.NfcService)?.HandleIntent(intent);
        }
    }
}
