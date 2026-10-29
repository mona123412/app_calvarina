using Android.App;
using Android.Content;

namespace calvarina.Platforms.Android.Device;

/// <summary>
/// "Fissa" l'app sullo schermo (blocco app / screen pinning di Android): home e app recenti
/// non portano fuori dall'app. Per le app normali Android chiede conferma e permette sempre di
/// sbloccare con il gesto di sistema (scorri in su e tieni premuto): non si può impedire, ma
/// ogni volta che l'app torna in primo piano il blocco viene richiesto di nuovo.
/// Su telefoni gestiti dal club (device owner) il blocco è totale e senza conferme.
/// </summary>
public static class KioskMode
{
    // Una sola richiesta per ogni volta che l'app è in primo piano: se il giocatore rifiuta,
    // non si insiste a ogni lettura NFC (che mette in pausa e riprende l'activity).
    private static bool _requested;

    /// <summary>Da chiamare in OnResume.</summary>
    public static void Enter(Activity activity)
    {
        if (_requested || IsActive(activity)) return;
        _requested = true;
        try { activity.StartLockTask(); }
        catch (Exception) { /* blocco non disponibile su questo telefono */ }
    }

    /// <summary>Da chiamare in OnStop: l'app è uscita dal primo piano, al ritorno si richiede il blocco.</summary>
    public static void Left() => _requested = false;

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
