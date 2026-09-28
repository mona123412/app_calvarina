using Microsoft.Extensions.Logging;
using NfcKit;
using calvarina.Services;
using ApiKit;

#if ANDROID
using AndroidNfc = NfcKit.NfcService;
#elif IOS
using IosNfc = NfcKit.NfcService;
#endif

namespace calvarina
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            builder.Services.AddMauiBlazorWebView();

            builder.Services.AddSingleton<SettingsService>();
            builder.Services.AddSingleton<GameState>();
            builder.Services.AddSingleton<GameManagementService>();
            builder.Services.AddSingleton<AppCardEmulationDataProvider>();
            builder.Services.AddSingleton<ICardEmulationDataProvider>(sp => sp.GetRequiredService<AppCardEmulationDataProvider>());

            // Aggiungi i servizi per gestire i comandi di gioco
            var apiConfig = new ApiConfig
            {
                BaseUrl = "http://localhost:5000", // Aggiorna con l'indirizzo del tuo server
                TimeoutSeconds = 30,
                PollingIntervalMs = 2000
            };
            builder.Services.AddSingleton<ApiConfig>(apiConfig);
            builder.Services.AddSingleton<ApiClientService>();
            builder.Services.AddSingleton<GameCommandHandler>();
            builder.Services.AddSingleton<PlayerCommandListener>();

#if ANDROID
            builder.Services.AddSingleton<INfcService, AndroidNfc>();
            builder.Services.AddSingleton<INativeSoundPlayer, AndroidNativeSoundPlayer>();
#elif IOS
            builder.Services.AddSingleton<INfcService, IosNfc>();
            builder.Services.AddSingleton<INativeSoundPlayer, NullNativeSoundPlayer>();
#else
            builder.Services.AddSingleton<INativeSoundPlayer, NullNativeSoundPlayer>();
#endif

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
