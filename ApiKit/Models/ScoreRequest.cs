using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class ScoreRequest
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("amount")]
        public int Amount { get; set; }
    }
}
