using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthService : IAuthService
{
    private readonly HttpClient _http;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly IRegistrationTokenStore _registrationTokenStore;
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    public AuthService(
        HttpClient http,
        ITokenStore tokenStore,
        CustomAuthStateProvider authStateProvider,
        IRegistrationTokenStore registrationTokenStore)
    {
        _http = http;
        _tokenStore = tokenStore;
        _authStateProvider = authStateProvider;
        _registrationTokenStore = registrationTokenStore;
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
    public async Task<bool> Register(MemberRegisterRequestModel registerRequest)
    {
        var res = await _http.PostAsJsonAsync("api/authentication/register", registerRequest);
        if (!res.IsSuccessStatusCode) return false;

        // If server returns a registration token, store it (do NOT notify auth state)
        var content = await res.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                var reg = JsonSerializer.Deserialize<RegistrationResponse>(content, _jsonOptions);
                if (!string.IsNullOrEmpty(reg?.RegistrationToken))
                {
                    _registrationTokenStore.SetRegistration(reg.RegistrationToken);
                    return true;
                }
                // if server returned a full LoginResponse instead, handle it (optional)
                var dto = JsonSerializer.Deserialize<LoginResponse>(content, _jsonOptions);
                if (dto?.AccessToken != null)
                {
                    _tokenStore.Set(dto.AccessToken);
                    _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
                    return true;
                }
            }
            catch { /* ignore and fallthrough */ }
        }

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
        _tokenStore.Clear(); // Clear local token store
        if (serverSide)
        {
            await _http.PostAsync("api/authentication/logout", null); // Notify server
        }
        _authStateProvider.NotifyUserLogout(); // Reset authentication state
    }

    public async Task<bool> IsUserAuthenticatedAsync()
    {
        var state = await _authStateProvider.GetAuthenticationStateAsync();
        return state.User?.Identity?.IsAuthenticated ?? false;
    }

    public async Task<bool> ResetPasswordAsync(ResetRequestModel requestModel)
    {
        var res = await _http.PostAsJsonAsync("api/authentication/reset-password", requestModel);
        if (!res.IsSuccessStatusCode) return false;
        return res.IsSuccessStatusCode;
    }
}