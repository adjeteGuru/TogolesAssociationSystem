namespace TogoleseSolidarity.Core.DTOs;

/// <summary>
/// Represents unpaid members grouped by campaign
/// </summary>
public record UnpaidMembersGroupedByCampaignResponse
{
    public Guid CampaignId { get; init; }
    public string? CampaignName { get; init; }
    public decimal? CampaignAmount { get; init; }
    public required IEnumerable<MemberRead> Members { get; init; }

    // Pagination metadata
    public int TotalCampaigns { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
