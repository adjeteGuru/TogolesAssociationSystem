using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class TokenRepository(
    AppDbContext dbContext,
    IOptions<JwtOptions> options,
    IHashingService hashingService) : ITokenRepository
{
    private string GetJwtSecret()
    {
        // Get secret from configuration
        // Priority: App Service Configuration → appsettings
        string? secret = options.Value.SigningkeySecret;

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT signing key 'SigningkeySecret' not found in configuration. " +
                "Ensure it is configured in Azure App Service Configuration " +
                "or appsettings.Development.json for local development.");
        }

        return secret;
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        Member? member = await dbContext.Members.SingleOrDefaultAsync(m => m.Email == email);

        if (member is null)
        {
            return default;
        }

        (string RefreshToken, DateTime ExpiresAt) result = CreateRefreshToken(member.Id);

        await dbContext.SaveChangesAsync();

        return result;
    }

    public string CreateToken(Guid Id, string Email, string firstName, string lastName, bool isAdmin, int expiresMinutes = 15)
    {        
        // Build signing credentials
            string secretValue = GetJwtSecret();
        SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
        SigningCredentials signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        // Define claims
        System.Security.Claims.Claim[] claimsForToken = new[]
        {
                new System.Security.Claims.Claim("sub", Id.ToString()),
                new System.Security.Claims.Claim("email", Email ?? string.Empty),
                new System.Security.Claims.Claim("given_name", firstName ?? string.Empty),
                new System.Security.Claims.Claim("family_name", lastName ?? string.Empty),
                new System.Security.Claims.Claim("isAdmin", isAdmin.ToString())
            };

        // Create JWT with custom issuer/audience (matches Program.cs validation)
        JwtSecurityToken jwtSecurityToken = new JwtSecurityToken(
            issuer: options.Value.Issuer,
            audience: options.Value.Audience,
            claims: claimsForToken,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: signingCredentials);

        // Serialize token
        string tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

        return tokenToReturn;
    }

    public async Task<RefreshToken?> GetRefreshToken(string rawToken)
    {
        string hashed = hashingService.Hash(rawToken);
        return await dbContext.RefreshTokens
            .Where(r => r.TokenHash == hashed && !r.Revoked)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task RevokeAsync(RefreshToken storedToken)
    {
        storedToken.Revoked = true;
        storedToken.RevokedAt = DateTime.UtcNow;
        dbContext.RefreshTokens.Update(storedToken);
        await dbContext.SaveChangesAsync();
    }

    public async Task RevokeAllRefreshTokensForUserAsync(Guid userId)
    {
        DateTime now = DateTime.UtcNow;

        // Find tokens for user that are not revoked and not expired
        List<RefreshToken> tokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        if (!tokens.Any())
            return;

        foreach (RefreshToken t in tokens)
        {
            t.Revoked = true;
            t.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync();
    }

    public async Task CleanupExpiredTokensAsync()
    {
        DateTime now = DateTime.UtcNow;

        // Find all expired or revoked tokens older than 30 days
        DateTime cutoffDate = now.AddDays(-30);

        List<RefreshToken> tokensToDelete = await dbContext.RefreshTokens
            .Where(t => (t.ExpiresAt < now || t.Revoked) && t.CreatedAt < cutoffDate)
            .ToListAsync();

        if (tokensToDelete.Any())
        {
            dbContext.RefreshTokens.RemoveRange(tokensToDelete);
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task<(string RefreshToken, DateTime ExpiresAt)> RotateRefreshTokenAsync(RefreshToken storedToken, string email)
    {
        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync();

        storedToken.Revoked = true;
        storedToken.RevokedAt = DateTime.UtcNow;

        dbContext.RefreshTokens.Update(storedToken);

        Member member = await dbContext.Members.SingleAsync(x => x.Email == email);

        (string RefreshToken, DateTime ExpiresAt) result = CreateRefreshToken(member.Id);

        await dbContext.SaveChangesAsync();

        await transaction.CommitAsync();

        return result;       
    }

    private static string GenerateRefreshToken()
    {
        return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    }

    private (string RefreshToken, DateTime ExpiresAt) CreateRefreshToken(Guid userId)
    {
        string rawRefreshToken = GenerateRefreshToken();

        RefreshToken token = new()
        {
            UserId = userId,
            TokenHash = hashingService.Hash(rawRefreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            Revoked = false
        };

        dbContext.RefreshTokens.Add(token);

        return (rawRefreshToken, token.ExpiresAt);
    }
}
