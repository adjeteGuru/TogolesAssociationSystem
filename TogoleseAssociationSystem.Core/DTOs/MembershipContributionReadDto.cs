using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.DTOs;

public class MembershipContributionReadDto
{
    public Guid Id { get; set; }
    public string? ContributionName { get; set; }
    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public string? MemberName { get; set; }
   // public string? ClientSecret { get; set; }
    public string? PaymentUrl { get; set; }
    public PaymentStatus PaymentStatus { get; set; }

    //public string PaymentIntentId { get; set; } = string.Empty;
}
