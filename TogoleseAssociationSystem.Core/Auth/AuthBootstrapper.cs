using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthBootstrapper : IAuthBootstrapper
{
    private readonly ITokenStore _tokenStore;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly ILogger<AuthBootstrapper> _logger;

    private const string AuthClientName =
        "TogoleseSolidarity.AuthAPI";

    public AuthBootstrapper(
        ITokenStore tokenStore,
        IHttpClientFactory httpClientFactory,
        CustomAuthStateProvider authStateProvider,
        ILogger<AuthBootstrapper> logger)
    {
        _tokenStore = tokenStore;
        _httpClientFactory = httpClientFactory;
        _authStateProvider = authStateProvider;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        try
        {
            // Already authenticated
            if (!string.IsNullOrWhiteSpace(_tokenStore.AccessToken))
            {
                return;
            }

            string? refreshToken =
                await _tokenStore.GetRefreshTokenAsync();

            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return;
            }

            HttpClient client =
                _httpClientFactory.CreateClient(AuthClientName);

            HttpResponseMessage response =
                await client.PostAsJsonAsync(
                    "api/authentication/refresh",
                    new RefreshTokenRequest
                    {
                        RefreshToken = refreshToken
                    });

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Bootstrap refresh failed with status {StatusCode}",
                    response.StatusCode);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    await _tokenStore.ClearAsync();
                }

                return;
            }

            LoginResponse? loginResponse =
                await response.Content
                    .ReadFromJsonAsync<LoginResponse>();

            if (string.IsNullOrWhiteSpace(loginResponse?.AccessToken))
            {
                _logger.LogWarning(
                    "Bootstrap refresh returned no access token.");

                return;
            }

            await _tokenStore.SetAsync(
                loginResponse.AccessToken,
                loginResponse.RefreshToken);

            _authStateProvider.NotifyUserAuthentication(
                loginResponse.AccessToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error during authentication bootstrap.");

            // User remains anonymous and can log in manually.
        }
    }
}
