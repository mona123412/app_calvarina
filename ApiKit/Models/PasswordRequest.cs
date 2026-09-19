using System.Text.Json.Serialization;

namespace ApiKit.Models;

public class PasswordRequest
{
    [JsonPropertyName("password")]
    public string Password { get; set; } = "";
}