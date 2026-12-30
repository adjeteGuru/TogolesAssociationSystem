using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class CampaignService(ICampaignRepository purposeRepository) : ICampaignService
{
    public Task<bool> EventCampaignsEnabledAsync(CancellationToken cancellationToken) =>
        purposeRepository.EventCampaignsEnabledAsync(cancellationToken);

    public Task SetEventCampaignsEnabledAsync(bool enabled, CancellationToken cancellationToken) =>
        purposeRepository.SetEventCampaignsEnabledAsync(enabled, cancellationToken);

    public Task<bool> OpenEventCampaignAsync(Campaign campaign, CancellationToken cancellationToken) =>
        purposeRepository.OpenEventCampaignAsync(campaign, cancellationToken);

    public async Task<IEnumerable<Campaign>> GetAllClosedCampaignsAsync()
    {
        return await purposeRepository.GetAllClosedCampaignsAsync();
    }

    public async Task<IEnumerable<Campaign>> GetAllOpenedCampaignsAsync()
    {
        return await purposeRepository.GetAllOpenedCampaignsAsync();
    }

    public async Task OpenNewCampaignAsync(Campaign contributionPurpose, string memberFullName)
    {
        await purposeRepository.OpenNewCampaignAsync(contributionPurpose, memberFullName);
    }

    public async Task<bool> CanCloseCampaignAsync(Guid purposeId)
    {
        return await purposeRepository.CanCloseCampaignAsync(purposeId);
    }

    public async Task<Campaign> GetCampaignByIdAsync(Guid purposeId)
    {
        return await purposeRepository.GetCampaignByIdAsync(purposeId);
    }

    public async Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs()
    {
        return await purposeRepository.FetchUnpaidContributionLogs();
    }

    public async Task CloseCampaignByIdAsync(Guid purposeId)
    {
        await purposeRepository.CloseCampaignByIdAsync(purposeId);
    }

    public async Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId)
    {
        await purposeRepository.RemoveUnpaidContributionLogAsync(memberId, contributionPurposeId);
    }
}
