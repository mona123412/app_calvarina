using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class FlagCodeSubmitResult
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";
}