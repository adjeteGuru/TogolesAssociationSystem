using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class ClaimService(IClaimRepository claimRepository) : IClaimService
{
    public async Task<Claim?> GetClaimByIdAsync(Guid id)
    {
        return await claimRepository.GetClaimByIdAsync(id);
    }

    public async Task<IEnumerable<Claim?>> GetClaimsAsync()
    {
        return await claimRepository.GetClaimsAsync();
    }

    public async Task CreateClaimAsync(Claim claim)
    {
        await claimRepository.CreateClaimAsync(claim);
    }
}
