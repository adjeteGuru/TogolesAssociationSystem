using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class TokenRepository : ITokenRepository
{
    private readonly AppDbContext dbContext;
    private readonly IOptions<AzureAdSettings> authOptions;
    private string secretForKey;

    public TokenRepository(
        AppDbContext dbContext,
        IOptions<KeyvaultSettings> options,
        IOptions<AzureAdSettings> authOptions)
    {
        this.dbContext = dbContext;
        this.authOptions = authOptions;
        this.secretForKey = options.Value.SecretForKey ?? throw new InvalidOperationException("SecretForKey is not configured.");
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        var member = await dbContext.Members.FirstOrDefaultAsync(m => m.Email == email);
        // create refresh token
        if (member is null)
        {
            return default;
        }
        var refreshToken = GenerateSecureToken(member);
        var hashed = Hash(refreshToken);

        var rt = new RefreshToken()
        {
            UserId = member.Id,
            TokenHash = hashed,
            ExpiresAt = DateTime.UtcNow.AddDays(30),
            CreatedAt = DateTime.UtcNow,
            Revoked = false
        };

        dbContext.RefreshTokens.Add(rt);
        await dbContext.SaveChangesAsync();
        return (refreshToken, rt.ExpiresAt);
    }

    public Task<string> CreateToken(Guid Id, string Email, int expiresMinutes = 15)
    {
        throw new NotImplementedException();
    }

    private string GenerateSecureToken(Member member)
    {
        var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretForKey));
        var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var claimsForToken = new[]
        {
            new System.Security.Claims.Claim("sub", member.Id.ToString()),
            new System.Security.Claims.Claim("given_name", member.FirstName ?? string.Empty),
            new System.Security.Claims.Claim("family_name", member.LastName ?? string.Empty),
            new System.Security.Claims.Claim("admin", member.IsAdmin.ToString()),
            new System.Security.Claims.Claim("email", member.Email ?? string.Empty)
        };

        var jwtSecurityToken = new JwtSecurityToken(
            issuer: authOptions.Value.Issuer, //https://sts.windows.net/{tenantId}/.
            audience: authOptions.Value.Audience,
            claims: claimsForToken,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(60),
            signingCredentials: signingCredentials);

        var tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

        return tokenToReturn;
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }
}
