using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class TokenService : ITokenService
{
    private readonly ITokenRepository tokenRepository;

    public TokenService(ITokenRepository tokenRepository)
    {
        this.tokenRepository = tokenRepository;
    }

    public async Task<string> CreateToken(Guid Id, string Email, string firstName, string lastName, bool isAdmin, int expiresMinutes = 15)
    {
        return await tokenRepository.CreateToken(Id, Email, firstName, lastName, isAdmin, expiresMinutes);
    }

    public async Task<RefreshToken> GetRefreshToken(string refreshToken)
    {
        return await tokenRepository.GetRefreshToken(refreshToken);
    }

    public async Task RevokeAllRefreshTokensForUserAsync(Guid userId)
    {
        await tokenRepository.RevokeAllRefreshTokensForUserAsync(userId);
    }

    public async Task RevokeAsync(RefreshToken storedToken)
    {
        await tokenRepository.RevokeAsync(storedToken);
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        (var refreshToken, var expiredAt) = await tokenRepository.StoreRefreshToken(email);
        return (refreshToken, expiredAt);
    }
}
