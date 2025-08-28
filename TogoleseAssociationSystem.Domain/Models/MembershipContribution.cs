using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Models;

public class MembershipContribution() : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string ContributionName { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime? DateOfContribution { get; set; }

    public Member? Member { get; set; }
    public Guid MemberId { get; set; }
}
