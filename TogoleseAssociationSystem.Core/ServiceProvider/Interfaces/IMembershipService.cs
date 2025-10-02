using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IMembershipService
{
    Task<MembershipContributionReadDto> CreateMembershipAsync(MembershipContributionToAdd contributionToAdd);
    Task ConfirmMembershipPaymentAsync(MembershipContributionToUpdate membershipToUpdate);
    Task<IEnumerable<MembershipContributionReadDto>> GetContributionsPaidAsync();
}
