using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class PlayerActionRequest
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }
    }

    public class ApiResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }
    }
}
