using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class TokenService : ITokenService
{
    private readonly ITokenRepository tokenRepository;

    public TokenService(ITokenRepository tokenRepository)
    {
        this.tokenRepository = tokenRepository;
    }

    public async Task<string> CreateToken(Guid Id, string Email, int expiresMinutes = 15)
    {
        return await tokenRepository.CreateToken(Id, Email, expiresMinutes);
    }

    public async Task<(string, DateTime)> StoreRefreshToken(string email)
    {
        (var refreshToken, var expiredAt) = await tokenRepository.StoreRefreshToken(email);
        return (refreshToken, expiredAt);
    }
}
