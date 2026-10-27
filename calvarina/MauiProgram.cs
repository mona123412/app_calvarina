using calvarina.Services.Audio;
using calvarina.Services.Cards;
using calvarina.Services.Emulation;
using calvarina.Services.Game;
using calvarina.Services.Platform;
using calvarina.Services.Settings;
using calvarina.Services.Ui;
using Calvarina.Client.Session;
using Microsoft.Extensions.Logging;
using NfcKit;

namespace calvarina;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts => fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular"));

        builder.Services.AddMauiBlazorWebView();

        // Impostazioni e dati salvati sul telefono
        builder.Services.AddSingleton<AppPreferences>();
        builder.Services.AddSingleton<SavedCardsStore>();
        builder.Services.AddSingleton<ReceivedCardsStore>();

        // Piattaforma Android (NFC, suoni, controllo del dispositivo)
        builder.Services.AddSingleton<INfcService, NfcService>();
        builder.Services.AddSingleton<ISoundPlayer, AndroidSoundPlayer>();
        builder.Services.AddSingleton<IDeviceControl, AndroidDeviceControl>();
        builder.Services.AddSingleton<SoundService>();

        // Emulazione carta NFC
        builder.Services.AddSingleton<EmulationService>();
        builder.Services.AddSingleton<ICardEmulationDataProvider>(sp => sp.GetRequiredService<EmulationService>());

        // Partita
        builder.Services.AddSingleton<GameSession>();
        builder.Services.AddSingleton<NoticeService>();
        builder.Services.AddSingleton<GameFlowState>();
        builder.Services.AddSingleton<GameSignals>();
        builder.Services.AddSingleton<SessionCoordinator>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
