using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Domain.Interfaces;

public interface ICampaignRepository
{
    Task<bool> CanCloseCampaignAsync(Guid purposeId);
    Task CloseCampaignByIdAsync(Guid purposeId);
    Task<IEnumerable<Campaign>> GetAllClosedCampaignsAsync();
    Task<IEnumerable<Campaign>> GetAllOpenedCampaignsAsync();

    Task OpenNewCampaignAsync(Campaign contributionPurpose, string memberFullName);
    Task<bool> EventCampaignsEnabledAsync(CancellationToken cancellationToken);
    Task SetEventCampaignsEnabledAsync(bool enabled, CancellationToken cancellationToken);
    Task<bool> OpenEventCampaignAsync(Campaign campaign, CancellationToken cancellationToken);
    //Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose);
    Task<Campaign> GetCampaignByIdAsync(Guid purposeId);
    Task<bool> SaveChangesAsync();
    Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs();
    Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId);
    //Task<ContributionPurpose> GetByNamesAsync(string purposeName, string fullName);

    //Task<bool> CampaignExistsForMemberAsync(Guid purposeId, string fullName)
}
