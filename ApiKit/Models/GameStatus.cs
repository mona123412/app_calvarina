using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class GameStatus
    {
        [JsonPropertyName("status")]
        public string Status { get; set; } = "lobby";

        [JsonPropertyName("mode")]
        public string Mode { get; set; } = "";

        [JsonPropertyName("player_count")]
        public int PlayerCount { get; set; }

        [JsonPropertyName("max_players")]
        public int MaxPlayers { get; set; }

        [JsonPropertyName("time_left_sec")]
        public int TimeLeftSec { get; set; }

        [JsonPropertyName("teams")]
        public bool Teams { get; set; }

        [JsonPropertyName("joinable")]
        public bool Joinable { get; set; }

        [JsonPropertyName("require_ready")]
        public bool RequireReady { get; set; }

        [JsonPropertyName("remote_pause")]
        public bool RemotePause { get; set; }

        [JsonPropertyName("countdown")]
        public int Countdown { get; set; }

        [JsonPropertyName("countdown_start_ms")]
        public long CountdownStartMs { get; set; }

        [JsonPropertyName("countdown_resume")]
        public bool CountdownResume { get; set; }

        [JsonPropertyName("game_start_ms")]
        public long GameStartMs { get; set; }

        [JsonPropertyName("time_minutes")]
        public int TimeMinutes { get; set; }

        [JsonPropertyName("nfc_flags")]
        public bool NfcFlags { get; set; } = true;

        [JsonPropertyName("flag_target")]
        public int FlagTarget { get; set; } = 1;

        [JsonPropertyName("flags_captured")]
        public int FlagsCaptured { get; set; }

        [JsonPropertyName("flag_stop_on_capture")]
        public bool FlagStopOnCapture { get; set; }

        [JsonPropertyName("flag_end_on_all")]
        public bool FlagEndOnAll { get; set; } = true;

        [JsonPropertyName("dominio_team")]
        public int DominioTeam { get; set; }

        [JsonPropertyName("bomb_defuse_code")]
        public string BombDefuseCode { get; set; } = "";

        [JsonPropertyName("end_reason")]
        public string EndReason { get; set; } = "";
    }
}
