using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class MembershipService(IMembershipRepository membershipRepository) : IMembershipService
{
    public Task<bool> RecordEventPaymentAsync(Contribution payment, CancellationToken cancellationToken) =>
        membershipRepository.RecordEventPaymentAsync(payment, cancellationToken);

    public async Task CreateMembership(Contribution membership)
    {
        await membershipRepository.CreateMembership(membership);
    }

    public async Task UpdateMembershipAsync(Contribution membership)
    {
        await membershipRepository.UpdateMembershipAsync(membership);
    }

    public async Task<IEnumerable<Contribution?>> GetContributionsAsync()
    {
        return await membershipRepository.GetContributionsAsync();
    }

    public async Task<Contribution?> GetMembershipByIdAsync(Guid id)
    {
        return await membershipRepository.GetMembershipByIdAsync(id);
    }

    public async Task<bool> HasUnpaidMembershipsAsync(Guid memberId)
    {
        return await membershipRepository.HasUnpaidMembershipsAsync(memberId);
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await membershipRepository.MarkContributionAsPaidAsync(contributionId);
    }

    public async Task<int> RemoveUnpaidMembershipsAsync(Guid memberId)
    {
        return await membershipRepository.RemoveUnpaidMembershipsAsync(memberId);
    }
}
