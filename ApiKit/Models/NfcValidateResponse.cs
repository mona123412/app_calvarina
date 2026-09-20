using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class NfcValidateResponse
{
    [JsonPropertyName("valid")]
    public bool Valid { get; set; }

    [JsonPropertyName("card_name")]
    public string CardName { get; set; } = "";

    [JsonPropertyName("card_team")]
    public int CardTeam { get; set; }
}
