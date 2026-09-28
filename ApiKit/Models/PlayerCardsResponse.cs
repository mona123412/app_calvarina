using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class PlayerCardsResponse
    {
        [JsonPropertyName("cards")]
        public List<NfcCardDto> Cards { get; set; } = new();

        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }
}
