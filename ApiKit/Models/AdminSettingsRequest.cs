using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class AdminSettingsRequest
{
    [JsonPropertyName("mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("max_players")]
    public int? MaxPlayers { get; set; }

    [JsonPropertyName("time_minutes")]
    public int? TimeMinutes { get; set; }

    [JsonPropertyName("teams")]
    public bool? Teams { get; set; }

    [JsonPropertyName("joinable")]
    public bool? Joinable { get; set; }

    [JsonPropertyName("require_ready")]
    public bool? RequireReady { get; set; }

    [JsonPropertyName("remote_pause")]
    public bool? RemotePause { get; set; }

    [JsonPropertyName("flag_use_nfc")]
    public bool? FlagUseNfc { get; set; }

    [JsonPropertyName("flag_target")]
    public int? FlagTarget { get; set; }

    [JsonPropertyName("flag_stop_on_capture")]
    public bool? FlagStopOnCapture { get; set; }

    [JsonPropertyName("flag_end_on_all")]
    public bool? FlagEndOnAll { get; set; }

    [JsonPropertyName("flag_type")]
    public string? FlagType { get; set; }

    [JsonPropertyName("flag_end_on_capture")]
    public bool? FlagEndOnCapture { get; set; }

    [JsonPropertyName("open_pages_from_lobby")]
    public bool? OpenPagesFromLobby { get; set; }

    [JsonPropertyName("open_pages_from_dashboard")]
    public bool? OpenPagesFromDashboard { get; set; }
}