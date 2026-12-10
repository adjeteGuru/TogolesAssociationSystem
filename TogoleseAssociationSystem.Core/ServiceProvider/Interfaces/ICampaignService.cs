using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Core.ServiceProvider.Interfaces;

public interface ICampaignService
{
    Task<IEnumerable<CampaignReadDto>> GetAllOpenedCampaignsAsync();
    Task<CampaignListResponse> GetAllOpenedCampaignsWithTotalsAsync();
    Task<IEnumerable<CampaignReadDto>> GetAvailableCampaignsForMemberAsync(Guid memberId);
    Task<IEnumerable<UnpaidMembersGroupedByCampaignResponse>> GetUnpaidMembersGroupedByCampaignAsync(string? searchLastName = null, bool bypassCache = false, int pageNumber = 1, int pageSize = 20);
    Task<CampaignReadDto> GetCampaignByIdAsync(Guid id);
    Task<CampaignReadDto> CreateAsync(CampaignToAddDto dto);
    Task CloseCampaignAsync(CampaignToUpdateDto purpose);
    Task<IEnumerable<UnpaidContributionLogDto>> FetchUnpaidContributionLogsAsync();
    Task<IEnumerable<CampaignReadDto>> GetAllClosedCampaignsAsync();
    /// <summary>
    /// Removes an unpaid contribution log for a specific member and campaign.
    /// </summary>
    Task RemoveUnpaidContributionLogAsync(UnpaidToRemoveDto unpaidToRemove);
    //Task<ContributionPurposeReadDto?> GetByNamesAsync(string purposeName, string? fullName);
}
