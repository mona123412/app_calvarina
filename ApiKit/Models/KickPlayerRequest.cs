using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class KickPlayerRequest
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }
    }
}
