using Microsoft.AspNetCore.Components.Authorization;
using System.Net.Http;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthService : IAuthService
{
    private readonly IHttpClientFactory _clientFactory;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly ITokenService _tokenService;

    public AuthService(IHttpClientFactory clientFactory, AuthenticationStateProvider authStateProvider, ITokenService tokenService)
    {
        _clientFactory = clientFactory;
        _authStateProvider = (CustomAuthStateProvider)authStateProvider;
        _tokenService = tokenService;
    }

    public async Task<bool> LoginAsync(string username, string password)
    {
        var client = _clientFactory.CreateClient("TogoleseSolidarity.API");
        var request = new LoginRequest { Email = username, Password = password };

        var response = await client.PostAsJsonAsync("auth/login", request);
        if (!response.IsSuccessStatusCode) return false;

        var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponse>();
        if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken)) return false;

        await _authStateProvider.MarkUserAsAuthenticatedAsync(tokenResponse.AccessToken);
        // Optionally save refresh token somewhere secure
        return true;
    }

    public async Task LogoutAsync()
    {
        await _authStateProvider.MarkUserAsLoggedOutAsync();
        // Optionally call API logout endpoint if needed
    }
}