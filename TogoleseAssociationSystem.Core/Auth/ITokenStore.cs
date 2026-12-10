namespace TogoleseSolidarity.Core.Auth;

public interface ITokenStore
{
    string? AccessToken { get; }
    string? RefreshToken { get; }
    Task SetAsync(string accessToken, string? refreshToken = null);
    Task<string?> GetRefreshTokenAsync();
    Task ClearAsync();
    void ClearAccessToken();
}
