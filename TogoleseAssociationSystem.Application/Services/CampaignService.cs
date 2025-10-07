using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class CampaignService(ICampaignRepository purposeRepository) : ICampaignService
{

    public async Task<IEnumerable<ContributionPurpose>> GetAllClosedCampaignsAsync()
    {
        return await purposeRepository.GetAllClosedCampaignsAsync();
    }

    public async Task<IEnumerable<ContributionPurpose>> GetAllOpenedCampaignsAsync()
    {
        return await purposeRepository.GetAllOpenedCampaignsAsync();
    }

    public async Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose)
    {
        await purposeRepository.OpenNewCampaignAsync(contributionPurpose);
    }

    public async Task<bool> CanCloseCampaignAsync(Guid purposeId)
    {
        return await purposeRepository.CanCloseCampaignAsync(purposeId);
    }

    public async Task CloseCampaignAsync(Guid purposeId)
    {
        if (!await CanCloseCampaignAsync(purposeId))
            throw new InvalidOperationException("Not all members have paid.");

        await purposeRepository.CloseCampaignByIdAsync(purposeId);
    }

    public async Task<ContributionPurpose> GetCampaignByIdAsync(Guid purposeId)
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
