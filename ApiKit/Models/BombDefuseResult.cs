using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class BombDefuseResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";
}