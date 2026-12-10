namespace TogoleseSolidarity.Core.Auth;

using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<CustomAuthStateProvider> _logger;

    public CustomAuthStateProvider(ITokenStore tokenStore, ILogger<CustomAuthStateProvider> logger)
    {
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        string? token = _tokenStore.AccessToken;

        if (string.IsNullOrWhiteSpace(token))
        {
            _logger.LogWarning("No access token found");
            return AnonymousState;
        }

        try
        {
            JwtSecurityTokenHandler handler = new();
            JwtSecurityToken jwt = handler.ReadJwtToken(token);

            _logger.LogWarning("JWT expires at {Expiry}, current UTC {Now}", jwt.ValidTo, DateTime.UtcNow);

            // Token expired
            if (jwt.ValidTo <= DateTime.UtcNow)
            {
                _logger.LogWarning("Access token expired. Returning anonymous state.");

                //_tokenStore.ClearAccessToken();

                return AnonymousState;
            }

            ClaimsIdentity identity =
                new(jwt.Claims, "jwtAuthType");

            return Task.FromResult(
                new AuthenticationState(
                    new ClaimsPrincipal(identity)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reading JWT token");
            _tokenStore.ClearAccessToken();

            return AnonymousState;
        }
    }

    public void NotifyUserAuthentication(string token)
    {
        JwtSecurityTokenHandler handler = new();
        JwtSecurityToken jwt = handler.ReadJwtToken(token);

        ClaimsIdentity identity =
            new(jwt.Claims, "jwtAuthType");

        ClaimsPrincipal user =
            new(identity);

        Task<AuthenticationState> authState =
            Task.FromResult(
                new AuthenticationState(user));

        NotifyAuthenticationStateChanged(authState);
    }

    public async Task NotifyUserLogout()
    {
        await _tokenStore.ClearAsync();

        ClaimsPrincipal anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Task<AuthenticationState> authState = Task.FromResult(new AuthenticationState(anonymous));
        NotifyAuthenticationStateChanged(authState);
    }

    private static Task<AuthenticationState> AnonymousState =>
    Task.FromResult(
        new AuthenticationState(
            new ClaimsPrincipal(
                new ClaimsIdentity())));
}