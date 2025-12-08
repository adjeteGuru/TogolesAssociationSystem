using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthService : IAuthService
{
    private readonly HttpClient _http;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly NavigationManager _nav;

    public AuthService(
        IHttpClientFactory httpFactory,
        ITokenStore tokenStore,
        CustomAuthStateProvider authStateProvider,
        NavigationManager nav)
    {
        _http = httpFactory.CreateClient("TogoleseSolidarity.API");
        _tokenStore = tokenStore;
        _authStateProvider = authStateProvider;
        _nav = nav;
    }

    public async Task<bool> Login(MemberLoginRequest loginRequest)
    {
        var res = await _http.PostAsJsonAsync("api/authentication/login",
            new { Email = loginRequest.Email, Password = loginRequest.Password });

        if (!res.IsSuccessStatusCode) return false;

        var dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
        _tokenStore.Set(dto!.AccessToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
        return true;
    }

    // Called at app startup
    public async Task<bool> TryBootstrapAsync()
    {
        var res = await _http.PostAsync("api/authentication/refresh", null);
        if (!res.IsSuccessStatusCode) return false;

        var dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
        _tokenStore.Set(dto!.AccessToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
        return true;
    }

    public async Task<string?> RefreshTokenAsync()
    {
        var res = await _http.PostAsync("api/authentication/refresh", null);
        if (!res.IsSuccessStatusCode) return null;

        var dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
        _tokenStore.Set(dto!.AccessToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
        return dto.AccessToken;
    }

    public async Task LogoutAsync(bool serverSide = true)
    {
        _tokenStore.Clear();
        if (serverSide) await _http.PostAsync("api/authentication/logout", null);
        _authStateProvider.NotifyUserLogout();
        _nav.NavigateTo("/login", forceLoad: true);
    }
}


//public class AuthService
//{
//    private readonly HttpClient _httpClient;
//    private readonly ILocalStorageService _localStorage;

//    public AuthService(IHttpClientFactory httpFactory, ILocalStorageService localStorage)
//    {
//        _httpClient = httpFactory.CreateClient("TogoleseSolidarity.API");
//        _localStorage = localStorage;
//    }

//    public async Task<bool> Login(MemberLoginRequest loginRequest)
//    {
//        var response = await _httpClient.PostAsJsonAsync("api/authentication/login",
//            new MemberLoginRequest { Email = loginRequest.Email, Password = loginRequest.Password });

//        if (!response.IsSuccessStatusCode) return false;

//        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
//        await _localStorage.SetItemAsync("accessToken", result.AccessToken);

//        return true;
//    }

//    public async Task Logout()
//    {
//        await _httpClient.PostAsync("api/authentication/logout", null);
//        await _localStorage.RemoveItemAsync("accessToken");
//    }

//    public async Task<string> RefreshToken()
//    {
//        var response = await _httpClient.PostAsync("api/authentication/refresh", null);

//        if (!response.IsSuccessStatusCode)
//        {
//            // Refresh failed → force logout
//            await Logout();
//            return null;
//        }

//        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
//        await _localStorage.SetItemAsync("accessToken", result.AccessToken);

//        return result.AccessToken;
//    }


//    //public async Task<string> RefreshToken()
//    //{
//    //    var response = await _httpClient.PostAsync("api/authentication/refresh", null);
//    //    if (!response.IsSuccessStatusCode) return null;

//    //    var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
//    //    await _localStorage.SetItemAsync("accessToken", result.AccessToken);
//    //    return result.AccessToken;
//    //}
//}


//public class AuthService : IAuthService
//{
//    private readonly IHttpClientFactory _clientFactory;
//    private readonly CustomAuthStateProvider _authStateProvider;
//    private readonly ITokenService _tokenService;

//    public AuthService(IHttpClientFactory clientFactory, AuthenticationStateProvider authStateProvider, ITokenService tokenService)
//    {
//        _clientFactory = clientFactory;
//        _authStateProvider = (CustomAuthStateProvider)authStateProvider;
//        _tokenService = tokenService;
//    }

//    public async Task<bool> LoginAsync(string username, string password)
//    {
//        var client = _clientFactory.CreateClient("TogoleseSolidarity.API");
//        var request = new MemberLoginRequest { Email = username, Password = password };

//        var response = await client.PostAsJsonAsync("api/authentication/login", request);
//        if (!response.IsSuccessStatusCode) return false;

//        var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
//        if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken)) return false;

//        await _authStateProvider.MarkUserAsAuthenticatedAsync(tokenResponse.AccessToken);
//        // Optionally save refresh token somewhere secure
//        return true;
//    }

//    public async Task LogoutAsync()
//    {
//        await _authStateProvider.MarkUserAsLoggedOutAsync();
//        // Optionally call API logout endpoint if needed
//    }
//}