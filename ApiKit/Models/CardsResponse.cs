using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class CardsResponse
{
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("cards")]
    public List<NfcCardDto> Cards { get; set; } = new();
}