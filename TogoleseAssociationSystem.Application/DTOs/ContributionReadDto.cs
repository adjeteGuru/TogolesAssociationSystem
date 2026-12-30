using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class ContributionReadDto
{
    public Guid Id { get; set; }
    public Guid CampaignId { get; set; }
    public string CampaignName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid? MemberId { get; set; }
    public string? MemberName { get; set; }
    public string? PaymentUrl { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}
