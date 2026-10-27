using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace calvarina.Platforms.Android.Emulation;

/// <summary>
/// Servizio in primo piano attivo mentre il telefono fa da carta NFC: tiene vivo il processo
/// anche con l'app in background e tiene lo schermo acceso (l'NFC funziona solo a schermo acceso).
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeConnectedDevice)]
public sealed class EmulationKeepAliveService : Service
{
    private const string ChannelId = "calvarina_emulation";
    private const int NotificationId = 4201;
    private PowerManager.WakeLock? _wakeLock;

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var notification = BuildNotification();
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            StartForeground(NotificationId, notification, ForegroundService.TypeConnectedDevice);
        else
            StartForeground(NotificationId, notification);

        AcquireScreenLock();
        return StartCommandResult.Sticky;
    }

    public override void OnDestroy()
    {
        if (_wakeLock?.IsHeld == true) _wakeLock.Release();
        _wakeLock = null;
        if (OperatingSystem.IsAndroidVersionAtLeast(24)) StopForeground(StopForegroundFlags.Remove);
        base.OnDestroy();
    }

    private void AcquireScreenLock()
    {
        if (_wakeLock?.IsHeld == true) return;
        if (GetSystemService(PowerService) is not PowerManager power) return;
#pragma warning disable CA1422 // non esiste un'alternativa moderna per tenere lo schermo acceso da un servizio
        _wakeLock = power.NewWakeLock(WakeLockFlags.ScreenDim | WakeLockFlags.AcquireCausesWakeup, "calvarina:emulation");
#pragma warning restore CA1422
        _wakeLock?.SetReferenceCounted(false);
        _wakeLock?.Acquire();
    }

    private Notification BuildNotification()
    {
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        if (OperatingSystem.IsAndroidVersionAtLeast(26) && manager.GetNotificationChannel(ChannelId) == null)
            manager.CreateNotificationChannel(new NotificationChannel(ChannelId, "Carta NFC", NotificationImportance.Low));

        var open = PendingIntent.GetActivity(this, 0, new Intent(this, typeof(MainActivity)).AddFlags(ActivityFlags.SingleTop),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = OperatingSystem.IsAndroidVersionAtLeast(26)
            ? new Notification.Builder(this, ChannelId)
#pragma warning disable CA1422
            : new Notification.Builder(this);
#pragma warning restore CA1422

        return builder
            .SetContentTitle("Calvarina")
            .SetContentText("Il telefono funziona come carta NFC")
            .SetSmallIcon(Resource.Drawable.ic_rifle_black)
            .SetContentIntent(open)
            .SetOngoing(true)
            .Build()!;
    }
}
