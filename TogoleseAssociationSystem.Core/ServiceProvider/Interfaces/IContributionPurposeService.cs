using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface IContributionPurposeService
{
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllOpenedCampaignsAsync();
    Task<ContributionPurposeReadDto> GetCampaignByIdAsync(Guid id);
    Task<ContributionPurposeReadDto> CreateAsync(ContributionPurposeToAddDto dto);
    Task CloseCampaignAsync(ContributionPurposeToUpdateDto purpose);
    Task<IEnumerable<UnpaidContributionLogDto>> FetchUnpaidContributionLogsAsync();
    Task<IEnumerable<ContributionPurposeReadDto>> GetAllClosedCampaignsAsync();
}
