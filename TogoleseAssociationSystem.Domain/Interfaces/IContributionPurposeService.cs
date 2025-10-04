using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface IContributionPurposeService
{
    Task<bool> CanCloseCampaignAsync(Guid purposeId);
    Task CloseCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<ContributionPurpose>> GetAllClosedCampaignsAsync();
    Task<IEnumerable<ContributionPurpose>> GetAllOpenedCampaignsAsync();
    Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose);
    Task<ContributionPurpose> GetCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs();
}