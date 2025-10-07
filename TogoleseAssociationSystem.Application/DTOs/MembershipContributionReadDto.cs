using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class MembershipContributionReadDto
{
    public Guid Id { get; set; }
    public Guid ContributionPurposeId { get; set; }
    public string ContributionPurposeName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public string? MemberName { get; set; }
    public string? PaymentUrl { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}
