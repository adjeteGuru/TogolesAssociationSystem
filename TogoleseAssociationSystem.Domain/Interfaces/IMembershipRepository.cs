using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IMembershipRepository
{
    Task<IEnumerable<Contribution>> GetContributionsAsync();
    Task CreateMembership(Contribution membership);
    Task UpdateMembershipAsync(Contribution membership);
    Task<bool> RecordEventPaymentAsync(Contribution payment, CancellationToken cancellationToken);
    Task<Contribution?> GetMembershipByIdAsync(Guid id);
    Task<IEnumerable<Contribution>> GetMemberContributionsByIdAsync(Guid memberId);
    Task MarkContributionAsPaidAsync(Guid id);
    Task<bool> SaveChangesAsync();

    /// <summary>
    /// Removes unpaid membership contributions from the member's Memberships collection
    /// </summary>
    /// <param name="memberId">The member's unique identifier</param>
    /// <returns>The number of unpaid contributions removed</returns>
    Task<int> RemoveUnpaidMembershipsAsync(Guid memberId);

    /// <summary>
    /// Checks if a member has any unpaid contributions
    /// </summary>
    /// <param name="memberId">The member's unique identifier</param>
    /// <returns>True if member has unpaid contributions, otherwise false</returns>
    Task<bool> HasUnpaidMembershipsAsync(Guid memberId);
}