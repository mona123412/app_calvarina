using System.Text.Json.Serialization;

namespace ApiKit.Models
{
    public class RegisterRequest
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("team")]
        public int Team { get; set; }
    }

    public class RegisterResponse
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
    }

    public class RegisterErrResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("error")]
        public string Error { get; set; } = "";
    }

    public class RegisterResult
    {
        public bool Success { get; set; }
        public int Id { get; set; }
        public string Error { get; set; } = "";
    }
}
