using System;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.Auth;

public class AuthMessageHandler : DelegatingHandler
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly ITokenStore _tokenStore;
    private readonly CustomAuthStateProvider _authStateProvider;

    // Use IHttpClientFactory to create a plain client for refresh calls to avoid circular DI
    public AuthMessageHandler(IHttpClientFactory httpFactory, ITokenStore tokenStore, CustomAuthStateProvider authStateProvider)
    {
        _httpFactory = httpFactory ?? throw new ArgumentNullException(nameof(httpFactory));
        _tokenStore = tokenStore ?? throw new ArgumentNullException(nameof(tokenStore));
        _authStateProvider = authStateProvider ?? throw new ArgumentNullException(nameof(authStateProvider));
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var token = _tokenStore.AccessToken;

        if (!string.IsNullOrEmpty(token))
        {
            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
            if (jwt.ValidTo <= DateTime.UtcNow)
            {
                // Use a plain client (no AuthMessageHandler) to call refresh and avoid recursion
                var plain = _httpFactory.CreateClient("TogoleseSolidarity.PlainAPI");
                var refreshResponse = await plain.PostAsync("api/authentication/refresh", null);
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
                    // Could not refresh → log out locally and short-circuit
                    _authStateProvider.NotifyUserLogout();
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized) { RequestMessage = request };
                }
            }
        }
        else
        {
            // No token → try bootstrap-refresh once using plain client
            var plain = _httpFactory.CreateClient("TogoleseSolidarity.PlainAPI");
            var refreshResponse = await plain.PostAsync("api/authentication/refresh", null);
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
                // still anonymous — continue but ensure no infinite refresh loop
            }
        }

        if (!string.IsNullOrEmpty(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, ct);
    }
}

