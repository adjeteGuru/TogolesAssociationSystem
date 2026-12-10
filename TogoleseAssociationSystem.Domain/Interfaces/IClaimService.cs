using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IClaimService
{
    Task CreateClaimAsync(Claim claim);
    Task<Claim?> GetClaimByIdAsync(Guid id);
    Task<IEnumerable<Claim?>> GetClaimsAsync();
}
