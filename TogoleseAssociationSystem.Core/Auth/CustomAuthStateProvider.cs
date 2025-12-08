using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using System.Text.Json;

namespace TogoleseSolidarity.Core.Auth;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
    private readonly ITokenStore _tokenStore;

    public CustomAuthStateProvider(ITokenStore tokenStore)
    {
        _tokenStore = tokenStore;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = _tokenStore.AccessToken;
        ClaimsIdentity identity = string.IsNullOrEmpty(token)
            ? new ClaimsIdentity()
            : new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt");

        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }

    public void NotifyUserAuthentication(string token)
    {
        var identity = new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt");
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity))));
    }

    public void NotifyUserLogout()
    {
        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()))));
    }

    private static IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        var payload = jwt.Split('.')[1];
        var jsonBytes = Convert.FromBase64String(PadBase64(payload));
        var kv = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes)!;
        return kv.Select(k => new Claim(k.Key, k.Value?.ToString() ?? ""));
    }

    private static string PadBase64(string s) =>
        s.Length % 4 == 0 ? s : s + new string('=', 4 - s.Length % 4);
}


//public class CustomAuthStateProvider : AuthenticationStateProvider
//{
//    private readonly ILocalStorageService _localStorage;

//    public CustomAuthStateProvider(ILocalStorageService localStorage)
//    {
//        _localStorage = localStorage;
//    }

//    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
//    {
//        var token = await _localStorage.GetItemAsync<string>("accessToken");

//        ClaimsIdentity identity = string.IsNullOrEmpty(token)
//            ? new ClaimsIdentity()
//            : new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt");

//        var user = new ClaimsPrincipal(identity);
//        return new AuthenticationState(user);
//    }

//    public void NotifyUserAuthentication(string token)
//    {
//        var identity = new ClaimsIdentity(ParseClaimsFromJwt(token), "jwt");
//        var user = new ClaimsPrincipal(identity);
//        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
//    }

//    public void NotifyUserLogout()
//    {
//        var identity = new ClaimsIdentity();
//        var user = new ClaimsPrincipal(identity);
//        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
//    }

//    private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
//    {
//        var payload = jwt.Split('.')[1];
//        var jsonBytes = Convert.FromBase64String(PadBase64(payload));
//        var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonBytes);
//        return keyValuePairs.Select(kvp => new Claim(kvp.Key, kvp.Value.ToString()));
//    }

//    private static string PadBase64(string base64) =>
//        base64.Length % 4 == 0 ? base64 : base64 + new string('=', 4 - base64.Length % 4);
//}


//public class CustomAuthStateProvider : AuthenticationStateProvider
//{
//    private readonly ITokenService _tokenService;
//    private readonly ClaimsPrincipal _anonymous = new(new ClaimsIdentity());

//    public CustomAuthStateProvider(ITokenService tokenService)
//    {
//        _tokenService = tokenService;
//    }

//    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
//    {
//        try
//        {
//            var token = await _tokenService.GetTokenAsync();
//            if (string.IsNullOrWhiteSpace(token))
//                return new AuthenticationState(_anonymous);

//            var exp = await _tokenService.GetTokenExpirationAsync();
//            if (exp == null || exp <= DateTime.UtcNow)
//            {
//                // Token expired
//                await _tokenService.RemoveTokenAsync();
//                return new AuthenticationState(_anonymous);
//            }

//            var claims = _tokenService.ParseClaimsFromJwt(token);
//            var identity = new ClaimsIdentity(claims, "jwt");
//            var user = new ClaimsPrincipal(identity);
//            return new AuthenticationState(user);
//        }
//        catch
//        {
//            return new AuthenticationState(_anonymous);
//        }
//    }

//    // Called after successful login to store token and notify components
//    public async Task MarkUserAsAuthenticatedAsync(string jwt)
//    {
//        await _tokenService.SetTokenAsync(jwt);

//        var claims = _tokenService.ParseClaimsFromJwt(jwt);
//        var identity = new ClaimsIdentity(claims, "jwt");
//        var user = new ClaimsPrincipal(identity);

//        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
//    }

//    public async Task MarkUserAsLoggedOutAsync()
//    {
//        await _tokenService.RemoveTokenAsync();
//        NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_anonymous)));
//    }
//}
