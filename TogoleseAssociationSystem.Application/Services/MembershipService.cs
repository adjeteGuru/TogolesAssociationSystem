using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class MembershipService(IMembershipRepository membershipRepository) : IMembershipService
{

    public async Task CreateMembership(MembershipContribution membership)
    {
        await membershipRepository.CreateMembership(membership);
    }

    public async Task<IEnumerable<MembershipContribution?>> GetContributionsAsync()
    {
        return await membershipRepository.GetContributionsAsync();
    }

    public async Task<MembershipContribution?> GetMembershipByIdAsync(Guid id)
    {
        return await membershipRepository.GetMembershipByIdAsync(id);
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await membershipRepository.MarkContributionAsPaidAsync(contributionId);
    }
}
