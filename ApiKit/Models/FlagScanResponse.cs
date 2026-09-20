using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class FlagScanResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("reason")]
        public string Reason { get; set; } = "";

        [JsonPropertyName("stolen")]
        public bool Stolen { get; set; }

        [JsonPropertyName("previous_owner")]
        public int PreviousOwner { get; set; }

        [JsonPropertyName("new_owner")]
        public int NewOwner { get; set; }

        [JsonPropertyName("game_ended")]
        public bool GameEnded { get; set; }

        [JsonPropertyName("winner_team")]
        public int WinnerTeam { get; set; }
    }
}
