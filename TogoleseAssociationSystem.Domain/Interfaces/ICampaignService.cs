using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface ICampaignService
{
    Task<bool> CanCloseCampaignAsync(Guid purposeId);
    Task CloseCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<ContributionPurpose>> GetAllClosedCampaignsAsync();
    Task<IEnumerable<ContributionPurpose>> GetAllOpenedCampaignsAsync();
    Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose, string memberFullName);
    Task<ContributionPurpose> GetCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs();
    /// <summary>
    /// Removes an unpaid contribution log for a specific member and campaign.
    /// </summary>
    Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId);
    //Task<ContributionPurpose> GetByNamesAsync(string purposeName, string fullName);
}