using Android.App;
using Android.Runtime;
using calvarina.Services.Emulation;
using calvarina.Services.Game;
using NfcKit;

namespace calvarina;

[Application]
public class MainApplication : MauiApplication
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership) { }

    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

    public override void OnCreate()
    {
        base.OnCreate();
        var services = IPlatformApplication.Current!.Services;

        // Fatto all'avvio del PROCESSO (non dell'activity): se Android avvia l'app solo per
        // rispondere a un lettore NFC, l'emulazione sa comunque quale ID trasmettere.
        NfcCardEmulatorService.DataProvider = services.GetRequiredService<ICardEmulationDataProvider>();

        // Collegamenti sempre attivi tra sessione di gioco, suoni, carte e messaggi.
        services.GetRequiredService<SessionCoordinator>();

        var emulation = services.GetRequiredService<EmulationService>();
        if (emulation.IsActive) _ = emulation.StartAsync();
    }
}
