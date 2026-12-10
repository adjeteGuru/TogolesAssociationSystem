namespace TogoleseSolidarity.Core.DTOs;

public class UpdateUnpaidMemberContributionStatusDto
{
    public Guid ContributionId { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public long? Amount { get; set; }
    public string? Currency { get; set; } = "GBP";
    public Guid MemberId { get; set; }
    public Guid CampaignId { get; set; }
    public DateTime DateOfContribution { get; set; } = DateTime.Today;
}
