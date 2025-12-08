namespace TogoleseSolidarity.Core.Auth;

public interface ITokenStore
{
    string? AccessToken { get; }
    void Set(string token);
    void Clear();
}
