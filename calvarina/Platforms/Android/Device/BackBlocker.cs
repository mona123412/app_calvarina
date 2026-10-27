using AndroidX.Activity;

namespace calvarina.Platforms.Android.Device;

/// <summary>Intercetta "indietro" (tasto e gesto, anche predittivo) e non fa nulla.</summary>
public sealed class BackBlocker : OnBackPressedCallback
{
    public BackBlocker() : base(true) { }

    public override void HandleOnBackPressed() { }
}
