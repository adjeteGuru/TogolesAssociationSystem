namespace TogoleseSolidarity.Application.DTOs;

public sealed class RefreshTokenResponse
{
    public string AccessToken { get; init; } = string.Empty;
    public string RefreshToken { get; init; } = string.Empty;
    public DateTime RefreshTokenExpires { get; init; }
}
