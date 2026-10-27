using Android.Content;
using Android.Content.PM;
using Android.Nfc;
using AndroidX.Core.Content;
using calvarina.Platforms.Android.Device;
using calvarina.Platforms.Android.Emulation;
using AndroidApp = Android.App.Application;

namespace calvarina.Services.Platform;

public sealed class AndroidDeviceControl : IDeviceControl
{
    private static Context Context => AndroidApp.Context;

    public bool HasNfcHardware => NfcAdapter.GetDefaultAdapter(Context) != null;

    public bool HasCardEmulation => Context.PackageManager?.HasSystemFeature(PackageManager.FeatureNfcHostCardEmulation) == true;

    public void ExitApp()
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            StopEmulationKeepAlive();
            var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
            KioskMode.Exit(activity);
            activity?.FinishAndRemoveTask();
            // Chiusura completa del processo, così non resta nulla in esecuzione (connessioni, timer).
            Task.Delay(400).ContinueWith(_ => Java.Lang.JavaSystem.Exit(0));
        });
    }

    public async Task StartEmulationKeepAliveAsync()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            try { await Permissions.RequestAsync<Permissions.PostNotifications>(); }
            catch (Exception) { /* senza permesso la notifica non si vede, ma il servizio funziona */ }
        }
        try
        {
            ContextCompat.StartForegroundService(Context, new Intent(Context, typeof(EmulationKeepAliveService)));
        }
        catch (Exception)
        {
            // Android non permette di avviarlo da background: ripartirà alla prossima apertura dell'app.
        }
    }

    public void StopEmulationKeepAlive() =>
        Context.StopService(new Intent(Context, typeof(EmulationKeepAliveService)));

    public void OpenNfcSettings()
    {
        var intent = new Intent(global::Android.Provider.Settings.ActionNfcSettings).AddFlags(ActivityFlags.NewTask);
        try { Context.StartActivity(intent); }
        catch (ActivityNotFoundException)
        {
            Context.StartActivity(new Intent(global::Android.Provider.Settings.ActionSettings).AddFlags(ActivityFlags.NewTask));
        }
    }
}
