using NfcKit;

namespace calvarina.Services
{
    public class AppCardEmulationDataProvider : ICardEmulationDataProvider
    {
        private readonly SettingsService _settings;

        public AppCardEmulationDataProvider(SettingsService settings)
        {
            _settings = settings;
        }

        public string? GetActiveCardId() => _settings.ActiveCardId;
    }
}
