using AndroidX.Activity;

namespace calvarina.Platforms.Android.Device;

/// <summary>
/// Intercetta "indietro" (tasto e gesto, anche predittivo) e non fa nulla.
/// Il BlazorWebView ha un suo gestore che, se la cronologia del WebView lo permette, torna alla
/// pagina precedente prima di arrivare qui: per questo l'app naviga sempre con <c>replace: true</c>
/// e la cronologia resta di una sola voce.
/// </summary>
public sealed class BackBlocker : OnBackPressedCallback
{
    public BackBlocker() : base(true) { }

    public override void HandleOnBackPressed() { }
}
