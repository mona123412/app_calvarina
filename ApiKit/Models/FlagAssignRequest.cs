using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class FlagAssignRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("uid")]
    public string Uid { get; set; } = "";
}