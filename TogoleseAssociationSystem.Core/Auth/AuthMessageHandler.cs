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
    private readonly ILogger<AuthMessageHandler> _logger;

    // Name must match registration in Program.cs: "TogoleseSolidarity.AuthAPI"
    private const string AuthClientName = "TogoleseSolidarity.AuthAPI";

    // Coordinate concurrent refreshes so only one refresh runs and others wait
    private Task<string?>? _refreshTask;
    private readonly object _refreshLock = new();

    public AuthMessageHandler(IHttpClientFactory httpFactory, ITokenStore tokenStore, CustomAuthStateProvider authStateProvider, ILogger<AuthMessageHandler> logger)
    {
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        // Get current token from store
        string? token = _tokenStore.AccessToken;

        // Use the plain auth client (registered with BaseAddress) for refresh calls.
        var plain = _httpFactory.CreateClient(AuthClientName);

        async Task<string?> DoRefreshAsync(CancellationToken cancellationToken)
        {
            try
            {
                if (plain.BaseAddress == null)
                {
                    // Defensive: avoid using relative URIs on a client without BaseAddress
                    throw new InvalidOperationException($"HttpClient '{AuthClientName}' does not have a BaseAddress configured.");
                }

                var refreshUri = new Uri(plain.BaseAddress, "api/authentication/refresh");
                _logger.LogDebug("AuthMessageHandler: starting refresh request to {Uri}", refreshUri);

                var refreshResponse = await plain.PostAsync(refreshUri, null, cancellationToken);
                if (!refreshResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("AuthMessageHandler: refresh failed with status {StatusCode}", refreshResponse.StatusCode);
                    return null;
                }

                var dto = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: cancellationToken);
                if (dto?.AccessToken != null)
                {
                    _tokenStore.Set(dto.AccessToken);
                    try { _authStateProvider.NotifyUserAuthentication(dto.AccessToken); } catch { /* swallow */ }
                    _logger.LogDebug("AuthMessageHandler: refresh succeeded");
                    return dto.AccessToken;
                }

                _logger.LogWarning("AuthMessageHandler: refresh returned no access token");
                return null;
            }
            catch (OperationCanceledException)
            {
                _logger.LogDebug("AuthMessageHandler: refresh cancelled");
                throw;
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
            var needsRefresh = false;
            if (!string.IsNullOrEmpty(token))
            {
                try
                {
                    var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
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
            lock (_refreshLock)
            {
                if (_refreshTask == null)
                {
                    _refreshTask = DoRefreshAsync(ct);
                }
            }

            try
            {
                var refreshed = await _refreshTask;
                return refreshed;
            }
            finally
            {
                // Clear the shared task so future refreshes can run when needed.
                lock (_refreshLock)
                {
                    _refreshTask = null;
                }
            }
        }

        // Wait for token / refresh to complete (this puts other calls on hold until refresh finishes)
        var effectiveToken = await EnsureTokenAsync();

        if (string.IsNullOrEmpty(effectiveToken) || !IsUserAuthenticated())
        {
            // refresh failed -> force local logout and short-circuit with 401
            try { _authStateProvider.NotifyUserLogout(); } catch { /* ignore */ }
            return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", effectiveToken);

        return await base.SendAsync(request, ct);
    }

    private bool IsUserAuthenticated()
    {
        var authState = _authStateProvider.GetAuthenticationStateAsync().Result;
        return authState.User?.Identity?.IsAuthenticated ?? false;
    }
}

