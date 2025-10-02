using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMembershipService
{
    Task<MembershipContribution?> GetMembershipByIdAsync(Guid id);
    Task<IEnumerable<MembershipContribution?>> GetContributionsAsync();
    Task CreateMembership(MembershipContribution membership);
    Task MarkContributionAsPaidAsync(Guid guid);
}
