using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Entities;

public class MembershipContribution : BaseEntity
{
    [Required]
    public Guid ContributionPurposeId { get; set; }

    public ContributionPurpose? ContributionPurpose { get; set; }

    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}
