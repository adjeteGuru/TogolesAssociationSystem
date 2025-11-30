namespace TogoleseSolidarity.Core.Auth;

public interface IAuthService
{
    Task<bool> LoginAsync(string username, string password);
    Task LogoutAsync();
}