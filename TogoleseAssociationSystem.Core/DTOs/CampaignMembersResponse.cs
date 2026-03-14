namespace TogoleseSolidarity.Core.DTOs;

/// <summary>
/// Response containing paid and unpaid members for a specific campaign
/// </summary>
public record CampaignMembersResponse
{
    public required IEnumerable<MemberRead> PaidMembers { get; init; }
    public required IEnumerable<MemberRead> UnpaidMembers { get; init; }
    public decimal TotalAmount { get; init; }

    // Pagination metadata for paid members
    public int PaidTotalCount { get; set; }
    public int PaidCurrentPage { get; set; }
    public int PaidPageSize { get; set; }
    public int PaidTotalPages { get; set; }

    // Pagination metadata for unpaid members
    public int UnpaidTotalCount { get; set; }
    public int UnpaidCurrentPage { get; set; }
    public int UnpaidPageSize { get; set; }
    public int UnpaidTotalPages { get; set; }
}
