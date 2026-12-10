using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class ContributionToAdd
{
    public Guid CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Currency { get; set; } = "GBP";
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public string MemberFirstName { get; set; } = string.Empty;
    public string MemberLastName { get; set; } = string.Empty;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
}
