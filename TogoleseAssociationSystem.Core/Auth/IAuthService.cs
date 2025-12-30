using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public interface IAuthService
{
    Task<bool> Login(MemberLoginRequest loginRequest);
    Task LogoutAsync(bool serverSide = true);
    Task<bool> TryBootstrapAsync();
    Task<string?> RefreshTokenAsync();
    Task<bool> Register(MemberRegisterRequestModel registerRequest);
    Task<bool> IsUserAuthenticatedAsync();
    Task<bool> ResetPasswordAsync(ResetRequestModel requestModel);
}