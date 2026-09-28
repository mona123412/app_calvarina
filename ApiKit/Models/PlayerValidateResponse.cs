using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class PlayerValidateResponse
    {
        [JsonPropertyName("valid")]
        public bool Valid { get; set; }

        [JsonPropertyName("reason")]
        public string Reason { get; set; } = "";

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("team")]
        public int Team { get; set; }
    }
}