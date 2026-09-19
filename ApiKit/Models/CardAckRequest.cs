using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class CardAckRequest
{
    [JsonPropertyName("player_id")]
    public int PlayerId { get; set; }

    [JsonPropertyName("version")]
    public int Version { get; set; }
}