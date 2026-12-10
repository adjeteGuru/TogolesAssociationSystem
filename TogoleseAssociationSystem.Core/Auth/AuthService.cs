using Microsoft.AspNetCore.Components.Authorization;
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
    public bool PasswordChangeRequired { get; private set; }
    public string? LastLoginError { get; private set; }
    public string? TemporaryPasswordChangeError { get; private set; }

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
        PasswordChangeRequired = false;
        LastLoginError = null;
        HttpResponseMessage res = await _http.PostAsJsonAsync("api/authentication/login",
            new { loginRequest.Email, loginRequest.Password });

        if (!res.IsSuccessStatusCode)
        {
            try
            {
                using JsonDocument errorDocument = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync());
                if (errorDocument.RootElement.TryGetProperty("message", out JsonElement message))
                {
                    LastLoginError = message.GetString();
                }
            }
            catch (JsonException)
            {
                // Keep the generic UI message if the server response isn't JSON.
            }

            return false;
        }

        LoginResponse? dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
        if (dto?.RequiresPasswordChange == true)
        {
            PasswordChangeRequired = true;
            return false;
        }

        if (dto is null || string.IsNullOrWhiteSpace(dto.AccessToken))
        {
            LastLoginError = "The login service returned an unexpected response. Please contact an administrator.";
            return false;
        }
        await _tokenStore.SetAsync(dto!.AccessToken, dto.RefreshToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);

        return true;
    }

    public async Task<bool> CompleteTemporaryPasswordChangeAsync(CompleteTemporaryPasswordChangeRequest request)
    {
        TemporaryPasswordChangeError = null;
        HttpResponseMessage response = await _http.PostAsJsonAsync("api/authentication/complete-temporary-password", request);
        if (!response.IsSuccessStatusCode)
        {
            try
            {
                using JsonDocument errorDocument = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                if (errorDocument.RootElement.TryGetProperty("message", out JsonElement message))
                {
                    TemporaryPasswordChangeError = message.GetString();
                }
            }
            catch (JsonException)
            {
                // Use a generic response-specific message for non-JSON errors.
            }

            TemporaryPasswordChangeError ??= response.StatusCode == System.Net.HttpStatusCode.TooManyRequests
                ? "Too many reset attempts. Wait before trying again or ask an administrator to issue a fresh temporary password."
                : "The reset request was rejected. Ask an administrator to issue a fresh temporary password.";
            return false;
        }

        LoginResponse? dto = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (dto is null || string.IsNullOrWhiteSpace(dto.AccessToken)) return false;

        await _tokenStore.SetAsync(dto.AccessToken, dto.RefreshToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
        PasswordChangeRequired = false;
        return true;
    }
    public async Task<bool> Register(MemberRegisterRequestModel registerRequest)
    {
        HttpResponseMessage res = await _http.PostAsJsonAsync("api/authentication/register", registerRequest);
        if (!res.IsSuccessStatusCode) return false;

        string content = await res.Content.ReadAsStringAsync();
        if (!string.IsNullOrWhiteSpace(content))
        {
            try
            {
                RegistrationResponse? reg = JsonSerializer.Deserialize<RegistrationResponse>(content, _jsonOptions);
                if (!string.IsNullOrEmpty(reg?.RegistrationToken))
                {
                    _registrationTokenStore.SetRegistration(reg.RegistrationToken);
                    return true;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing registration response: {ex.Message}");
            }
        }

        return false;
    }

    public async Task<string?> RefreshTokenAsync()
    {
        HttpResponseMessage res = await _http.PostAsync("api/authentication/refresh", null);
        if (!res.IsSuccessStatusCode) return null;

        LoginResponse? dto = await res.Content.ReadFromJsonAsync<LoginResponse>();
        await _tokenStore.SetAsync(dto!.AccessToken, dto.RefreshToken);
        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
        return dto.AccessToken;
    }

    public async Task LogoutAsync(bool serverSide = true)
    {
        try
        {
            if (serverSide)
            {
                string? refreshToken = await _tokenStore.GetRefreshTokenAsync();
                await _http.PostAsJsonAsync(
                    "api/authentication/logout",
                    new { refreshToken });
            }
        }
        catch
        {
            // Ignore server failures
        }
        finally
        {
             await _tokenStore.ClearAsync();
            await _authStateProvider.NotifyUserLogout();
        }
    }

    public async Task<bool> IsUserAuthenticatedAsync()
    {
        AuthenticationState state = await _authStateProvider.GetAuthenticationStateAsync();
        return state.User?.Identity?.IsAuthenticated ?? false;
    }

    public async Task<bool> ResetPasswordAsync(ResetRequestModel requestModel)
    {
        string? accessToken = _tokenStore.AccessToken;
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return false;
        }

        using HttpRequestMessage request = new(HttpMethod.Post, "api/authentication/reset-password")
        {
            Content = JsonContent.Create(requestModel)
        };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        HttpResponseMessage res = await _http.SendAsync(request);
        if (!res.IsSuccessStatusCode) return false;
        return res.IsSuccessStatusCode;
    }
}