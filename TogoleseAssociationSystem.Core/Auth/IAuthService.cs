using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public interface IAuthService
{
    string? LastLoginError { get; }
    string? TemporaryPasswordChangeError { get; }
    Task<bool> Login(MemberLoginRequest loginRequest);
    bool PasswordChangeRequired { get; }
    Task<bool> CompleteTemporaryPasswordChangeAsync(CompleteTemporaryPasswordChangeRequest request);
    Task LogoutAsync(bool serverSide = true);
    //Task<bool> TryBootstrapAsync();
    Task<string?> RefreshTokenAsync();
    Task<bool> Register(MemberRegisterRequestModel registerRequest);
    Task<bool> IsUserAuthenticatedAsync();
    Task<bool> ResetPasswordAsync(ResetRequestModel requestModel);
}