using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public interface IAuthService
{
    Task<bool> Login(MemberLoginRequest loginRequest);
    Task LogoutAsync(bool serverSide = true);
    Task<bool> TryBootstrapAsync();
    Task<string?> RefreshTokenAsync();
}