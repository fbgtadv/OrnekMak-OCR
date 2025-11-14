using System.Text.Json.Serialization;

namespace OrnekMakOCR.Models;

public class AuthenticationResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; set; }
}

