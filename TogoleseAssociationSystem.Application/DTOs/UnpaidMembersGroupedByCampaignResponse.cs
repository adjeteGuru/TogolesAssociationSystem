namespace TogoleseSolidarity.Application.DTOs;

/// <summary>
/// Represents unpaid members grouped by campaign
/// </summary>
public record UnpaidMembersGroupedByCampaignResponse
{
    public Guid CampaignId { get; init; }
    public string? CampaignName { get; init; }
    public decimal? CampaignAmount { get; init; }
    public required IEnumerable<MemberRead> Members { get; init; }
}
