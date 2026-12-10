namespace TogoleseSolidarity.Application.DTOs;

/// <summary>
/// Response containing paid and unpaid members for a specific campaign
/// </summary>
public record CampaignMembersResponse
{
    public required IEnumerable<MemberRead> PaidMembers { get; init; }
    public required IEnumerable<MemberRead> UnpaidMembers { get; init; }
    public decimal TotalAmount { get; init; }
}
