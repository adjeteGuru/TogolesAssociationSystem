using System.Text.Json.Serialization;

namespace TogoleseSolidarity.Core.DTOs;

public class LoginResponse
{
    [JsonPropertyName("requiresPasswordChange")]
    public bool RequiresPasswordChange { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpires { get; set; }
}
