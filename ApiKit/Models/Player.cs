using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class Player
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("team")]
        public int Team { get; set; }

        [JsonPropertyName("connected")]
        public bool Connected { get; set; }

        [JsonPropertyName("ready")]
        public bool Ready { get; set; }

        [JsonPropertyName("score")]
        public int Score { get; set; }
    }

    public class PlayersResponse
    {
        [JsonPropertyName("players")]
        public List<Player> Players { get; set; } = new();
    }
}
