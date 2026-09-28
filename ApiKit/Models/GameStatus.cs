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

        [JsonPropertyName("game_start_ms")]
        public long GameStartMs { get; set; }

        [JsonPropertyName("time_minutes")]
        public int TimeMinutes { get; set; }

        [JsonPropertyName("dominio_team")]
        public int DominioTeam { get; set; }

        [JsonPropertyName("bomb_defuse_code")]
        public string BombDefuseCode { get; set; } = "";

        [JsonPropertyName("end_reason")]
        public string EndReason { get; set; } = "";

        // Cattura Bandiera settings
        [JsonPropertyName("flag_use_nfc")]
        public bool FlagUseNfc { get; set; }

        [JsonPropertyName("flag_type")]
        public string FlagType { get; set; } = "statica";

        [JsonPropertyName("flag_target")]
        public int FlagTarget { get; set; }

        [JsonPropertyName("flag_stop_on_capture")]
        public bool FlagStopOnCapture { get; set; }

        [JsonPropertyName("flag_end_on_all")]
        public bool FlagEndOnAll { get; set; }

        [JsonPropertyName("flag_reset_on_capture")]
        public bool FlagResetOnCapture { get; set; }

        // Flag ownership (runtime, catturabandiera)
        [JsonPropertyName("flag_version")]
        public int FlagVersion { get; set; }

        [JsonPropertyName("flag_ownership")]
        public Dictionary<string, int>? FlagOwnership { get; set; }

        // Card version for sync
        [JsonPropertyName("card_version")]
        public int CardVersion { get; set; }

        [JsonPropertyName("fetch_cards_version")]
        public int FetchCardsVersion { get; set; }

        // Page access settings
        [JsonPropertyName("open_pages_from_lobby")]
        public bool OpenPagesFromLobby { get; set; }

        [JsonPropertyName("open_pages_from_dashboard")]
        public bool OpenPagesFromDashboard { get; set; }
    }
}
