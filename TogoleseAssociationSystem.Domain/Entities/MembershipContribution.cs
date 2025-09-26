using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Entities;

public class MembershipContribution() : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string ContributionName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}
