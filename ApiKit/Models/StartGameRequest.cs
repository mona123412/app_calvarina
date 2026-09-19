using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class StartGameRequest
{
    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "deathmatch";

    [JsonPropertyName("time_minutes")]
    public int TimeMinutes { get; set; } = 10;
}