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

        // Redirect here
        _nav.NavigateTo("/createmember", forceLoad: true);
        return true;
    }


    // Called at app startup
    public async Task<bool> TryBootstrapAsync()
    {
        try
        {
            var res = await _http.PostAsync("api/authentication/refresh", null);
            if (!res.IsSuccessStatusCode) return false;

            var dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
            _tokenStore.Set(dto!.AccessToken);
            _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
            return true;
        }
        catch (HttpRequestException)
        {
            // API not reachable
            return false;
        }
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