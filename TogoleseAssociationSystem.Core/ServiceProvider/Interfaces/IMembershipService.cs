using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IMembershipService
{
    Task<ContributionReadDto> CreateMembershipAsync(ContributionToAdd contributionToAdd);
    Task ConfirmMembershipPaymentAsync(ContributionToUpdate membershipToUpdate);
    Task<int> CleanupUnpaidMembershipsAsync(Guid memberId);
}
