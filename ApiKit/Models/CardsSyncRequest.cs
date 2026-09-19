using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class CardsSyncRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("cards")]
    public List<NfcCardDto> Cards { get; set; } = new();
}