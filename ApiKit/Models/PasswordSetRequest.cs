using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class PasswordSetRequest
{
    [JsonPropertyName("current_password")]
    public string CurrentPassword { get; set; } = "";

    [JsonPropertyName("new_password")]
    public string NewPassword { get; set; } = "";
}