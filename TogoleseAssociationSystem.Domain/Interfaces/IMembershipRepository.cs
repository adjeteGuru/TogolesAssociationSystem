using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMembershipRepository
{
    Task<IEnumerable<Contribution>> GetContributionsAsync();
    Task CreateMembership(Contribution membership);
    Task<Contribution?> GetMembershipByIdAsync(Guid id);
    Task<IEnumerable<Contribution>> GetMemberContributionsByIdAsync(Guid memberId);
    Task MarkContributionAsPaidAsync(Guid id);
    Task<bool> SaveChangesAsync();
}