using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface ICampaignService
{
    Task<bool> CanCloseCampaignAsync(Guid purposeId);
    Task CloseCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<Campaign>> GetAllClosedCampaignsAsync();
    Task<IEnumerable<Campaign>> GetAllOpenedCampaignsAsync();
    Task OpenNewCampaignAsync(Campaign contributionPurpose, string memberFullName);
    Task<bool> EventCampaignsEnabledAsync(CancellationToken cancellationToken);
    Task SetEventCampaignsEnabledAsync(bool enabled, CancellationToken cancellationToken);
    Task<bool> OpenEventCampaignAsync(Campaign campaign, CancellationToken cancellationToken);
    Task<Campaign> GetCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs();
    /// <summary>
    /// Removes an unpaid contribution log for a specific member and campaign.
    /// </summary>
    Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId);
}