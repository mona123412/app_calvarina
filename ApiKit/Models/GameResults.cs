using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class TeamResult
    {
        [JsonPropertyName("team")]
        public int Team { get; set; }

        [JsonPropertyName("team_name")]
        public string TeamName { get; set; } = "";

        [JsonPropertyName("deaths")]
        public int Deaths { get; set; }

        [JsonPropertyName("flags")]
        public int Flags { get; set; }

        [JsonPropertyName("held_seconds")]
        public long HeldSeconds { get; set; }

        [JsonPropertyName("result")]
        public string Result { get; set; } = "";

        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("winner")]
        public bool Winner { get; set; }
    }

    public class PlayerResultItem
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("team")]
        public int Team { get; set; }

        [JsonPropertyName("score")]
        public int Score { get; set; }

        [JsonPropertyName("result")]
        public string Result { get; set; } = "";
    }

    public class GameResultsResponse
    {
        [JsonPropertyName("valid")]
        public bool Valid { get; set; }

        [JsonPropertyName("mode")]
        public string Mode { get; set; } = "";

        [JsonPropertyName("end_reason")]
        public string EndReason { get; set; } = "";

        [JsonPropertyName("defuse_time_sec")]
        public int DefuseTimeSec { get; set; }

        [JsonPropertyName("winner_team")]
        public int WinnerTeam { get; set; }

        [JsonPropertyName("teams")]
        public List<TeamResult> Teams { get; set; } = new();

        [JsonPropertyName("players")]
        public List<PlayerResultItem> Players { get; set; } = new();
    }

    public class ClaimDominioRequest
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("team")]
        public int Team { get; set; }
    }

    public class DefuseRequest
    {
        [JsonPropertyName("player_id")]
        public int PlayerId { get; set; }

        [JsonPropertyName("code")]
        public string Code { get; set; } = "";
    }

    public class DefuseResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("reason")]
        public string Reason { get; set; } = "";
    }
}
