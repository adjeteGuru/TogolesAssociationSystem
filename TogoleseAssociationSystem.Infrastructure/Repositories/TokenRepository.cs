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
        // Get secret from configuration (set by Program.cs from either appsettings or Key Vault)
        return configuration["my-secret"]
            ?? configuration["Authentication:SecretForKey"]
            ?? throw new InvalidOperationException("JWT secret not configured");
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        var member = await dbContext.Members.SingleAsync(m => m.Email == email);
        // create refresh token
        if (member is null)
        {
            return default;
        }
        var refreshToken = GenerateSecureToken(member);

        var hashed = hashingService.Hash(refreshToken);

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
            var secretValue = GetJwtSecret();
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
            var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            // Define claims
            var claimsForToken = new[]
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
            var tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

            return Task.FromResult(tokenToReturn);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            throw;
        }
    }


    private string GenerateSecureToken(Member member)
    {
        try
        {
            var secretValue = GetJwtSecret();
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
            var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claimsForToken = new[]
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

            var tokenToReturn = new JwtSecurityTokenHandler().WriteToken(jwtSecurityToken);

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
        var hashed = hashingService.Hash(rawToken);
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
        var now = DateTime.UtcNow;

        // Find tokens for user that are not revoked and not expired (optional)
        var tokens = await dbContext.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .ToListAsync();

        if (!tokens.Any())
            return;

        foreach (var t in tokens)
        {
            t.RevokedAt = now;
        }

        await dbContext.SaveChangesAsync();
    }
}
