namespace TogoleseSolidarity.Core.Auth;

public class TokenStore : ITokenStore
{
    private string? _token;
    public string? AccessToken => _token;
    public void Set(string token) => _token = token;
    public void Clear() => _token = null;
}
