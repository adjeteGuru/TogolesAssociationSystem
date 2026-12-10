using Microsoft.Extensions.Logging;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthMessageHandler : DelegatingHandler
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;
    private readonly ITokenRefreshCoordinator _refreshCoordinator;
    private readonly ILogger<AuthMessageHandler> _logger;

    // Name must match registration in Program.cs: "TogoleseSolidarity.AuthAPI"
    private const string AuthClientName = "TogoleseSolidarity.AuthAPI";

    public AuthMessageHandler(IHttpClientFactory httpFactory, ITokenStore tokenStore, CustomAuthStateProvider authStateProvider, ITokenRefreshCoordinator refreshCoordinator, ILogger<AuthMessageHandler> logger)
    {
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
        _refreshCoordinator = refreshCoordinator;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        // Get current token from store
        string? token = _tokenStore.AccessToken;

        // Use the plain auth client (registered with BaseAddress) for refresh calls.
        HttpClient plain = _httpFactory.CreateClient(AuthClientName);

        async Task<string?> DoRefreshAsync(CancellationToken cancellationToken)
        {
            try
            {
                if (plain.BaseAddress == null)
                {
                    // Defensive: avoid using relative URIs on a client without BaseAddress
                    throw new InvalidOperationException($"HttpClient '{AuthClientName}' does not have a BaseAddress configured.");
                }

                Uri refreshUri = new Uri(plain.BaseAddress, "api/authentication/refresh");

                // Get refresh token from store
                string? refreshToken = await _tokenStore.GetRefreshTokenAsync();

                if (string.IsNullOrEmpty(refreshToken))
                {
                    _logger.LogWarning("AuthMessageHandler: no refresh token available");
                    return null;
                }

                // Send refresh token in request body (for cross-domain scenarios)
                var refreshRequest = new { refreshToken };

                using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));

                HttpResponseMessage refreshResponse = await plain.PostAsJsonAsync(refreshUri, refreshRequest, timeoutCts.Token);

                if (!refreshResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AuthMessageHandler: refresh failed with status {StatusCode}", refreshResponse.StatusCode);
                    return null;
                }

                LoginResponse? dto = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
                if (dto?.AccessToken != null)
                {
                    await _tokenStore.SetAsync(dto.AccessToken, dto.RefreshToken);
                    try { _authStateProvider.NotifyUserAuthentication(dto.AccessToken); } catch { /* swallow */ }

                    return dto.AccessToken;
                }

                _logger.LogWarning("AuthMessageHandler: refresh returned no access token");
                return null;
            }
            catch (OperationCanceledException ex)
            {
                _logger.LogWarning(ex, "AuthMessageHandler: refresh timed out or was cancelled");

                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "AuthMessageHandler: refresh exception");
                return null;
            }
        }

        async Task<string?> EnsureTokenAsync()
        {
            // Quick check: if token exists, check expiry (with small clock skew)
            bool needsRefresh = false;
            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
                    // refresh if token is expired or will expire within next 30 seconds
                    needsRefresh = jwt.ValidTo <= DateTime.UtcNow.AddSeconds(30);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "AuthMessageHandler: invalid token, will attempt refresh");
                    needsRefresh = true;
                }
            }
            else
            {
                // no token -> attempt bootstrap refresh
                needsRefresh = true;
            }

            if (!needsRefresh) return token;

            // Ensure only one refresh runs; other callers await the same task
            return await _refreshCoordinator.RefreshAsync(() => DoRefreshAsync(ct));
        }

        // Wait for token / refresh to complete (this puts other calls on hold until refresh finishes)
        string? effectiveToken = await EnsureTokenAsync();

        if (string.IsNullOrEmpty(effectiveToken))
        {
            try
            {
                await _authStateProvider.NotifyUserLogout();
            }
            catch
            {
            }

            return new HttpResponseMessage(HttpStatusCode.Unauthorized)
            {
                RequestMessage = request
            };
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", effectiveToken);

        return await base.SendAsync(request, ct);
    }
}

