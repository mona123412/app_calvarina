using Android.App;
using AndroidX.Core.View;

namespace calvarina.Platforms.Android.Device;

/// <summary>Nasconde barra di stato e di navigazione (riappaiono solo un attimo con uno swipe).</summary>
public static class SystemBars
{
    public static void Hide(Activity activity)
    {
        var window = activity.Window;
        if (window?.DecorView == null) return;
        var controller = WindowCompat.GetInsetsController(window, window.DecorView);
        if (controller == null) return;
        controller.Hide(WindowInsetsCompat.Type.SystemBars());
        controller.SystemBarsBehavior = WindowInsetsControllerCompat.BehaviorShowTransientBarsBySwipe;
    }
}
