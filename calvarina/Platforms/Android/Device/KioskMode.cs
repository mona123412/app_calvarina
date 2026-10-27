using Android.App;
using Android.Content;

namespace calvarina.Platforms.Android.Device;

/// <summary>
/// "Fissa" l'app sullo schermo (blocco app / screen pinning di Android): home e app recenti
/// non portano fuori dall'app. Per le app normali Android chiede conferma la prima volta;
/// su telefoni gestiti dal club (device owner) il blocco è totale e senza conferme.
/// </summary>
public static class KioskMode
{
    private static bool _requested;

    public static void Enter(Activity activity)
    {
        if (_requested || IsActive(activity)) return;
        _requested = true;
        try { activity.StartLockTask(); }
        catch (Exception) { /* blocco non disponibile su questo telefono */ }
    }

    public static void Exit(Activity? activity)
    {
        if (activity == null || !IsActive(activity)) return;
        try { activity.StopLockTask(); }
        catch (Exception) { /* non era attivo */ }
    }

    private static bool IsActive(Activity activity) =>
        activity.GetSystemService(Context.ActivityService) is ActivityManager am
        && am.LockTaskModeState != global::Android.App.LockTaskMode.None;
}
