using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IContributionPurposeRepository
{
    Task<bool> CanClosePurpose(Guid purposeId);
    Task ClosePurpose(Guid purposeId);
    Task<IEnumerable<ContributionPurpose>> GetAllContributionPurposes();
    Task<IEnumerable<MembershipContribution>> GetMemberContributionHistory(Guid memberId);
    Task OpenNewPurpose(ContributionPurpose contributionPurpose);
    Task RecordMemberPayment(Guid purposeId, Guid memberId, long amount, string currency, DateTime date);
    Task RegisterMember(Guid memberId);
    Task<ContributionPurpose> GetPurpose(Guid purposeId);
    Task<bool> SaveChangesAsync();
    Task UpdateStatusAsync(ContributionPurpose purpose);
}
