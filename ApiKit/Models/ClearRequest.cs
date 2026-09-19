using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class ClearRequest
{
    [JsonPropertyName("what")]
    public string What { get; set; } = "";
}