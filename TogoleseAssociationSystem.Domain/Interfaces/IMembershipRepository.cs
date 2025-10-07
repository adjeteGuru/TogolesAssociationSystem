using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMembershipRepository
{
    Task<IEnumerable<MembershipContribution>> GetContributionsAsync();
    Task CreateMembership(MembershipContribution membership);
    Task<MembershipContribution?> GetMembershipByIdAsync(Guid id);
    Task<IEnumerable<MembershipContribution>> GetMemberContributionsByIdAsync(Guid memberId);
    Task MarkContributionAsPaidAsync(Guid id);
    Task<bool> SaveChangesAsync();
}