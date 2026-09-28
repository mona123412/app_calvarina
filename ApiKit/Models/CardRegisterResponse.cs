using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class CardRegisterResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = "";

        [JsonPropertyName("card_id")]
        public string CardId { get; set; } = "";
    }
}