using calvarina.Models;
using Microsoft.JSInterop;
using System.Text.Json;

namespace calvarina.Services
{
    public class SettingsService
    {
        public string ActiveCardId { get; set; } = string.Empty;
        public bool SoundEnabled
        {
            get => Preferences.Get(nameof(SoundEnabled), true);
            set => Preferences.Set(nameof(SoundEnabled), value);
        }

        public List<VirtualCard> GetCards()
        {
            var json = Preferences.Get("VirtualCards", "[]");
            return JsonSerializer.Deserialize<List<VirtualCard>>(json) ?? new List<VirtualCard>();
        }

        public void SaveCards(List<VirtualCard> cards)
        {
            var json = JsonSerializer.Serialize(cards);
            Preferences.Set("VirtualCards", json);
        }

        public async Task PlaySound(IJSRuntime js, string soundName)
        {
            if (!SoundEnabled) return;
            try
            {
                await js.InvokeVoidAsync(soundName);
            }
            catch { /* Ignore */ }
        }
    }
}
