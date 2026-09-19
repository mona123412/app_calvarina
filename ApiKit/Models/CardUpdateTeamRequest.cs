using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class CardUpdateTeamRequest
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("team")]
    public int Team { get; set; }
}