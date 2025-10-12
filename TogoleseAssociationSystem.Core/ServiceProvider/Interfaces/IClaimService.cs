using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IClaimService
{
    Task<ClaimReadDto> CreateClaimAsync(ClaimToAdd claimToAdd);
    Task<ClaimReadDto> GetClaimByIdAsync(Guid id);
    Task<IEnumerable<ClaimReadDto>> GetClaimsAsync();
}
