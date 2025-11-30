using Microsoft.JSInterop;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace TogoleseSolidarity.Core.Auth;

public class TokenService : ITokenService
{
    private const string TokenKey = "authToken";
    private readonly IJSRuntime _jsRuntime;

    public TokenService(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task SetTokenAsync(string token)
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenKey, token);
    }

    public async Task<string?> GetTokenAsync()
    {
        return await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenKey);
    }

    public async Task RemoveTokenAsync()
    {
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenKey);
    }

    public async Task<DateTime?> GetTokenExpirationAsync()
    {
        var token = await GetTokenAsync();
        if (string.IsNullOrWhiteSpace(token)) return null;

        var claims = ParseClaimsFromJwt(token);
        var expClaim = claims.FirstOrDefault(c => c.Type == "exp" || c.Type == "http://schemas.microsoft.com/ws/2008/06/identity/claims/expiration");
        if (expClaim == null) return null;

        if (long.TryParse(expClaim.Value, out var secondsSinceEpoch))
        {
            var dateTime = DateTimeOffset.FromUnixTimeSeconds(secondsSinceEpoch).UtcDateTime;
            return dateTime;
        }

        // Some tokens emit exp as seconds or as JSON number; attempt parse double
        if (double.TryParse(expClaim.Value, out var dbl))
        {
            var dateTime = DateTimeOffset.FromUnixTimeSeconds((long)dbl).UtcDateTime;
            return dateTime;
        }

        return null;
    }

    public IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        if (string.IsNullOrWhiteSpace(jwt)) yield break;

        var parts = jwt.Split('.');
        if (parts.Length < 2) yield break;

        string payload = parts[1];
        // Pad base64 if needed
        payload = payload.Replace('-', '+').Replace('_', '/');
        switch (payload.Length % 4)
        {
            case 2: payload += "=="; break;
            case 3: payload += "="; break;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(payload);
        }
        catch
        {
            yield break;
        }

        var json = Encoding.UTF8.GetString(bytes);
        using var doc = JsonDocument.Parse(json);
        foreach (var prop in doc.RootElement.EnumerateObject())
        {
            // Map common claim names
            var claimType = prop.Name switch
            {
                "sub" => ClaimTypes.NameIdentifier,
                "name" => ClaimTypes.Name,
                "unique_name" => ClaimTypes.Name,
                _ => prop.Name
            };

            var value = prop.Value.ValueKind switch
            {
                JsonValueKind.String => prop.Value.GetString() ?? string.Empty,
                JsonValueKind.Number => prop.Value.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => prop.Value.GetRawText()
            };

            yield return new Claim(claimType, value);
        }
    }
}