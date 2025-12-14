using Microsoft.AspNetCore.Components;
using System.Net.Http.Json;
using System.Text.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthService : IAuthService
{
    /*
    Pseudocode / Plan (detailed):
    - Send POST to "api/authentication/register" with the provided registerRequest.
    - If the HTTP response is not successful, return false.
    - Read the response content as a string.
      - If the content is empty or whitespace: registration succeeded but server returned no body -> return true.
      - If there is content:
        - Attempt to deserialize the content to LoginResponse using case-insensitive JSON options.
        - If deserialization succeeds and contains an AccessToken:
          - Store the token in the token store.
          - Notify the authentication state provider of the authentication.
        - If deserialization fails (JsonException) or token is missing:
          - Treat as successful registration but without automatic sign-in.
    - Return true on successful registration handling.
    - Keep existing behavior for Login, TryBootstrapAsync, RefreshTokenAsync, and LogoutAsync unchanged.
    - Add appropriate using for System.Text.Json and handle JSON parsing errors gracefully to avoid the conversion exception observed.
    */

    private readonly HttpClient _http;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly NavigationManager _nav;

    // Accept HttpClient directly so the instance configured in the WASM app
    // (with BrowserRequestCredentials.Include) is used and cookies are sent.
    public AuthService(
        HttpClient http,
        ITokenStore tokenStore,
        CustomAuthStateProvider authStateProvider,
        NavigationManager nav)
    {
        _http = http;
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

        // Navigate client-side so Blazor re-renders and routes correctly
        _nav.NavigateTo("/createmember");
        return true;
    }

    public async Task<bool> Register(MemberRegisterRequestModel registerRequest)
    {
        var res = await _http.PostAsJsonAsync("api/authentication/register", registerRequest);
        if (!res.IsSuccessStatusCode) return false;

        // Safely handle responses that may not be a LoginResponse (e.g., empty body or different DTO)
        try
        {
            var content = await res.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(content))
            {
                // Registration succeeded but server returned no JSON body (common when returning 201 Created)
                return true;
            }

            // Attempt to deserialize to LoginResponse (case-insensitive)
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var dto = JsonSerializer.Deserialize<LoginResponse>(content, options);

            if (dto is not null && !string.IsNullOrEmpty(dto.AccessToken))
            {
                _tokenStore.Set(dto.AccessToken);
                _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
            }

            return true;
        }
        catch (JsonException)
        {
            // Registration succeeded but response JSON didn't match LoginResponse; ignore and return success
            return true;
        }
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

        // Use client-side navigation (no forceLoad) so Blazor routing and component rendering remain intact
        _nav.NavigateTo("/login");
    }
}