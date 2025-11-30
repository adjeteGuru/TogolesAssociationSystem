using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace TogoleseSolidarity.Core.Auth;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly ITokenService _tokenService;
    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

    public CustomAuthStateProvider(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        try
        {
            var token = await _tokenService.GetTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
                return new AuthenticationState(_anonymous);

            var exp = await _tokenService.GetTokenExpirationAsync();
            if (exp == null || exp <= DateTime.UtcNow)
            {
                // Token expired
                await _tokenService.RemoveTokenAsync();
                return new AuthenticationState(_anonymous);
            }

            var claims = _tokenService.ParseClaimsFromJwt(token);
            var identity = new ClaimsIdentity(claims, "jwt");
            var user = new ClaimsPrincipal(identity);
            return new AuthenticationState(user);
        }
        catch
        {
            return new AuthenticationState(_anonymous);
        }
    }

    // Called after successful login to store token and notify components
    public async Task MarkUserAsAuthenticatedAsync(string jwt)
    {
        await _tokenService.SetTokenAsync(jwt);

        var claims = _tokenService.ParseClaimsFromJwt(jwt);
        var identity = new ClaimsIdentity(claims, "jwt");
        var user = new ClaimsPrincipal(identity);

        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
    }

    public async Task MarkUserAsLoggedOutAsync()
    {
        await _tokenService.RemoveTokenAsync();
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
    }
}
