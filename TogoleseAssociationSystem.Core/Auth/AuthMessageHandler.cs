using Blazored.LocalStorage;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;

namespace TogoleseSolidarity.Core.Auth;

public class AuthMessageHandler : DelegatingHandler
{
    private readonly ITokenStore _tokenStore;
    private readonly AuthService _authService;

    public AuthMessageHandler(ITokenStore tokenStore, AuthService authService)
    {
        _tokenStore = tokenStore;
        _authService = authService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var token = _tokenStore.AccessToken;

        if (!string.IsNullOrEmpty(token))
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            if (jwt.ValidTo <= DateTime.UtcNow)
            {
                token = await _authService.RefreshTokenAsync();
            }
        }
        else
        {
            // First request after reload with no token → try bootstrap refresh
            token = await _authService.RefreshTokenAsync();
        }

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return await base.SendAsync(request, ct);
        }

        // Could not refresh → force logout and stop
        await _authService.LogoutAsync(serverSide: false);
        return new HttpResponseMessage(HttpStatusCode.Unauthorized);
    }
}


//public class AuthMessageHandler : DelegatingHandler
//{
//    private readonly ILocalStorageService _localStorage;
//    private readonly AuthService _authService;

//    public AuthMessageHandler(ILocalStorageService localStorage, AuthService authService)
//    {
//        _localStorage = localStorage;
//        _authService = authService;
//    }

//    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
//    {
//        var token = await _localStorage.GetItemAsync<string>("accessToken");

//        if (!string.IsNullOrEmpty(token))
//        {
//            // Check expiry
//            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
//            if (jwt.ValidTo < DateTime.UtcNow)
//            {
//                // Refresh
//                token = await _authService.RefreshToken();
//            }

//            if (!string.IsNullOrEmpty(token))
//            {
//                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
//            }
//        }

//        return await base.SendAsync(request, cancellationToken);
//    }
//}

