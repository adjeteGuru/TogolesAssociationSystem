using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface ICampaignService
{
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllOpenedCampaignsAsync();
    Task<ContributionPurposeReadDto> GetCampaignByIdAsync(Guid id);
    Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto);
    Task CloseCampaignAsync(ContributionPurposeToUpdateDto purpose);
    Task<IEnumerable<UnpaidContributionLogDto>> FetchUnpaidContributionLogsAsync();
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllClosedCampaignsAsync();
    /// <summary>
    /// Removes an unpaid contribution log for a specific member and campaign.
    /// </summary>
    Task RemoveUnpaidContributionLogAsync(UnpaidToRemoveDto unpaidToRemove);
    //Task<ContributionPurposeReadDto?> GetByNamesAsync(string purposeName, string? fullName);
}
