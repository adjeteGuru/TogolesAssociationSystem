using Azure.Security.KeyVault.Secrets;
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
    private readonly SecretClient secretClient;

    public TokenRepository(
        AppDbContext dbContext,
        IOptions<KeyvaultSettings> options,
        IOptions<AzureAdSettings> authOptions,
        SecretClient secretClient)
    {
        this.dbContext = dbContext;
        this.authOptions = authOptions;
        this.secretClient = secretClient;   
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
        try
        {
            // 1. Retrieve secret from Key Vault
            KeyVaultSecret secret = secretClient.GetSecret("jwt-secret");
            string secretValue = secret.Value;

            // 2. Build signing credentials
            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
            var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            // 3. Define claims
            var claimsForToken = new[]
            {
                new System.Security.Claims.Claim("sub", Id.ToString()),
                new System.Security.Claims.Claim("email", Email ?? string.Empty)
            };

            // 4. Create JWT
            var jwtSecurityToken = new JwtSecurityToken(
                issuer: authOptions.Value.Issuer,
                audience: authOptions.Value.Audience,
                claims: claimsForToken,
                notBefore: DateTime.UtcNow,
                expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
                signingCredentials: signingCredentials);

            // 5. Serialize token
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
            KeyVaultSecret secret = secretClient.GetSecret("jwt-secret");
            string secretValue = secret.Value;

            var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secret.Value));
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
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            throw;
        }
    }

    private static string Hash(string value)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(bytes);
    }

    public async Task<RefreshToken> GetRefreshToken(string refreshToken)
    {
        var hashed = Hash(refreshToken);

        var storedToken = await dbContext.RefreshTokens
          .FirstOrDefaultAsync(rt => rt.TokenHash == hashed && !rt.Revoked);
        
        if (storedToken == null)
        {
            return null;
        }

        return storedToken;
    }

    public async Task RevokeAsync(RefreshToken storedToken)
    {
        storedToken.Revoked = true;
        dbContext.RefreshTokens.Update(storedToken);
        await dbContext.SaveChangesAsync();      
    }
}
