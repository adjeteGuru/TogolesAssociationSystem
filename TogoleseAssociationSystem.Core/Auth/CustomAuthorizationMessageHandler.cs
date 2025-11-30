using System.Net.Http.Headers;

namespace TogoleseSolidarity.Core.Auth;

public class CustomAuthorizationMessageHandler : DelegatingHandler
{
    private readonly ITokenService _tokenService;

    public CustomAuthorizationMessageHandler(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenService.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
