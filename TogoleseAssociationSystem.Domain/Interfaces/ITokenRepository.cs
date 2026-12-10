using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface ITokenRepository
{
    Task<(string, DateTime)> StoreRefreshToken(string email);
    string CreateToken(Guid Id, string Email, string firstName, string lastName, bool isAdmin, int expiresMinutes = 15);
    Task<RefreshToken> GetRefreshToken(string refreshToken);
    Task RevokeAsync(RefreshToken storedToken);
    Task RevokeAllRefreshTokensForUserAsync(Guid userId);
    Task CleanupExpiredTokensAsync();
    Task<(string RefreshToken, DateTime ExpiresAt)> RotateRefreshTokenAsync(RefreshToken storedToken, string email);
}