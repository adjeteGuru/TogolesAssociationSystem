using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class TokenRepository(
    AppDbContext dbContext,
    IConfiguration configuration,
    IOptions<AzureAdSettings> authOptions,
    IHashingService hashingService) : ITokenRepository
{
    private string GetJwtSecret()
    {
        // Get secret from configuration (automatically loaded from Key Vault in production, appsettings in dev)
        // The Key Vault secret name is "signingkey-secret"
        return configuration["signingkey-secret"]
            ?? throw new InvalidOperationException("JWT secret 'signingkey-secret' not found in configuration. Ensure Key Vault is configured properly or secret exists in appsettings for development.");
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        Member? member = await dbContext.Members.SingleAsync(m => m.Email == email);
        // create refresh token
        if (member is null)
        {
            return default;
        }
        string refreshToken = GenerateSecureToken(member);

        string hashed = hashingService.Hash(refreshToken);

        var rt = new RefreshToken()
        {
            UserId = member.Id,
            TokenHash = hashed,
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow,
            Revoked = false
        };

        dbContext.RefreshTokens.Add(rt);
        await dbContext.SaveChangesAsync();
        return (refreshToken, rt.ExpiresAt);
    }

    public Task<string> CreateToken(Guid Id, string Email, string firstName, string lastName, bool isAdmin, int expiresMinutes = 15)
    {
        try
        {
            // Build signing credentials
            string secretValue = GetJwtSecret();
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
            var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            // Define claims
            System.Security.Claims.Claim[] claimsForToken = new[]
            {
                new System.Security.Claims.Claim("sub", Id.ToString()),
                new System.Security.Claims.Claim("email", Email ?? string.Empty),
                new System.Security.Claims.Claim("given_name", firstName ?? string.Empty),
                new System.Security.Claims.Claim("family_name", lastName ?? string.Empty),
                new System.Security.Claims.Claim("isAdmin", isAdmin.ToString())
            };

            // Create JWT
            var jwtSecurityToken = new JwtSecurityToken(
                issuer: authOptions.Value.Issuer,
                audience: authOptions.Value.Audience,
                claims: claimsForToken,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
                signingCredentials: signingCredentials);

            // Serialize token
            string tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

            return Task.FromResult(tokenToReturn);
        }
        catch (Exception)
        {
            throw;
        }
    }


    private string GenerateSecureToken(Member member)
    {
        try
        {
            string secretValue = GetJwtSecret();
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
            var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            System.Security.Claims.Claim[] claimsForToken = new[]
            {
                new System.Security.Claims.Claim("sub", member.Id.ToString()),
                new System.Security.Claims.Claim("given_name", member.FirstName ?? string.Empty),
                new System.Security.Claims.Claim("family_name", member.LastName ?? string.Empty),
                new System.Security.Claims.Claim("isAdmin", member.IsAdmin.ToString() ?? Convert.ToString(false)),
                new System.Security.Claims.Claim("email", member.Email ?? string.Empty)
            };

            var jwtSecurityToken = new JwtSecurityToken(
                issuer: authOptions.Value.Issuer,
                audience: authOptions.Value.Audience,
                claims: claimsForToken,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(60),
                signingCredentials: signingCredentials);

            string tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

            return tokenToReturn;

        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            throw;
        }
    }
    public async Task<RefreshToken?> GetRefreshToken(string rawToken)
    {
        string hashed = hashingService.Hash(rawToken);
        return await dbContext.RefreshTokens
            .SingleOrDefaultAsync(r => r.TokenHash == hashed && !r.Revoked);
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

        // Find tokens for user that are not revoked and not expired (optional)
        List<RefreshToken> tokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        if (!tokens.Any())
            return;

        foreach (RefreshToken? t in tokens)
        {
            t.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync();
    }
}
