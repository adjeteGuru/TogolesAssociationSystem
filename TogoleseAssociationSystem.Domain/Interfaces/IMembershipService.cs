using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMembershipService
{
    Task<Contribution?> GetMembershipByIdAsync(Guid id);
    Task<IEnumerable<Contribution?>> GetContributionsAsync();
    Task CreateMembership(Contribution membership);
    Task MarkContributionAsPaidAsync(Guid guid);
}
