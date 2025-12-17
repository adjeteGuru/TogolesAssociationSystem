using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthMessageHandler : DelegatingHandler
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;

    // Name must match registration in Program.cs: "TogoleseSolidarity.AuthAPI"
    private const string AuthClientName = "TogoleseSolidarity.AuthAPI";

    public AuthMessageHandler(IHttpClientFactory httpFactory, ITokenStore tokenStore, CustomAuthStateProvider authStateProvider)
    {
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = _tokenStore.AccessToken;

        // Use the plain auth client (registered with BaseAddress) for refresh calls.
        var plain = _httpFactory.CreateClient(AuthClientName);

        // Helper that uses absolute URI to avoid "relative URI on client with no BaseAddress" problems.
        async Task<HttpResponseMessage> PostRefreshAsync()
        {
            if (plain.BaseAddress == null)
            {
                // Defensive: avoid using relative URIs on a client without BaseAddress
                throw new InvalidOperationException($"HttpClient '{AuthClientName}' does not have a BaseAddress configured.");
            }

            var refreshUri = new Uri(plain.BaseAddress, "api/authentication/refresh");
            return await plain.PostAsync(refreshUri, null);
        }

        if (!string.IsNullOrEmpty(token))
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            if (jwt.ValidTo <= DateTime.UtcNow)
            {
                var refreshResponse = await PostRefreshAsync();
                if (refreshResponse.IsSuccessStatusCode)
                {
                    var dto = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>();
                    if (dto?.AccessToken != null)
                    {
                        _tokenStore.Set(dto.AccessToken);
                        _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
                        token = dto.AccessToken;
                    }
                }
                else
                {
                    // failed refresh → logout locally and short-circuit
                    _authStateProvider.NotifyUserLogout();
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
                }
            }
        }
        else
        {
            // try bootstrap refresh once
            var refreshResponse = await PostRefreshAsync();
            if (refreshResponse.IsSuccessStatusCode)
            {
                var dto = await refreshResponse.Content.ReadFromJsonAsync<LoginResponse>();
                if (dto?.AccessToken != null)
                {
                    _tokenStore.Set(dto.AccessToken);
                    _authStateProvider.NotifyUserAuthentication(dto.AccessToken);
                    token = dto.AccessToken;
                }
            }
        }

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, ct);
    }
}

