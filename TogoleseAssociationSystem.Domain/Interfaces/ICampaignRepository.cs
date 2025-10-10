using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface ICampaignRepository
{
    Task<bool> CanCloseCampaignAsync(Guid purposeId);
    Task CloseCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<ContributionPurpose>> GetAllClosedCampaignsAsync();
    Task<IEnumerable<ContributionPurpose>> GetAllOpenedCampaignsAsync();

    Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose, string memberFullName);
    //Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose);
    Task<ContributionPurpose> GetCampaignByIdAsync(Guid purposeId);
    Task<bool> SaveChangesAsync();
    Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs();
    Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId);
    //Task<ContributionPurpose> GetByNamesAsync(string purposeName, string fullName);

    //Task<bool> CampaignExistsForMemberAsync(Guid purposeId, string fullName)
}
