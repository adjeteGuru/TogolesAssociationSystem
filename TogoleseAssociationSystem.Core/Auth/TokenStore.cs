using Microsoft.JSInterop;

namespace TogoleseSolidarity.Core.Auth;

public class TokenStore : ITokenStore
{
    private readonly IJSRuntime _jsRuntime;
    private string? _accessToken;
    private string? _refreshToken;

    public TokenStore(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public string? AccessToken => _accessToken;
    public string? RefreshToken => _refreshToken;

    public async Task SetAsync(string accessToken, string? refreshToken = null)
    {
        _accessToken = accessToken;

        if (!string.IsNullOrEmpty(refreshToken))
        {
            _refreshToken = refreshToken;
            // Store refresh token in sessionStorage (more secure than localStorage for sensitive tokens)
            try
            {
                await _jsRuntime.InvokeVoidAsync("sessionStorage.setItem", "refreshToken", refreshToken);
            }
            catch
            {
                // Ignore JS interop errors during prerendering
            }
        }
    }

    public async Task ClearAsync()
    {
        _accessToken = null;
        _refreshToken = null;

        try
        {
            await _jsRuntime.InvokeVoidAsync(
                "sessionStorage.removeItem",
                "refreshToken");
        }
        catch
        {
        }
    }

    public async Task<string?> GetRefreshTokenAsync()
    {
        if (!string.IsNullOrEmpty(_refreshToken))
            return _refreshToken;

        try
        {
            _refreshToken = await _jsRuntime.InvokeAsync<string?>("sessionStorage.getItem", "refreshToken");
            return _refreshToken;
        }
        catch
        {
            return null;
        }
    }

    public void ClearAccessToken()
    {
        _accessToken = null;
    }
}