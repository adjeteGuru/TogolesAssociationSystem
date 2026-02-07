using TogoleseSolidarity.Core.Auth;

namespace TogoleseSolidarity.Core.Auth;

public class TokenStore : ITokenStore
{
    private string? _accessToken;
    public string? AccessToken => _accessToken;
    public void Set(string token) => _accessToken = token;
    public void Clear() => _accessToken = null;
}