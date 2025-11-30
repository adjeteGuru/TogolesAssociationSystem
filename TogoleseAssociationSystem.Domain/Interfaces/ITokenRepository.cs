namespace TogoleseSolidarity.Domain.Interfaces;

public interface ITokenRepository
{
    Task<(string, DateTime)> StoreRefreshToken(string email);

    Task<string> CreateToken(Guid Id, string Email, int expiresMinutes = 15);
}