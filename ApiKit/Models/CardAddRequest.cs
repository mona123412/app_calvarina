using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class CardAddRequest
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}