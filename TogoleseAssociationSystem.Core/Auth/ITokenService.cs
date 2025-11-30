using System.Security.Claims;

namespace TogoleseSolidarity.Core.Auth;

public interface ITokenService
{
    Task SetTokenAsync(string token);
    Task<string?> GetTokenAsync();
    Task RemoveTokenAsync();
    Task<DateTime?> GetTokenExpirationAsync();
    IEnumerable<Claim> ParseClaimsFromJwt(string jwt);
}
