using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Entities;

public class Contribution : BaseEntity
{
    [Required]
    public Guid CampaignId { get; set; }

    public Campaign? Campaign { get; set; }

    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid? MemberId { get; set; }
    public Guid? ArchivedContributorId { get; set; }
    [MaxLength(50)]
    public string? ArchivedFirstName { get; set; }
    [MaxLength(50)]
    public string? ArchivedLastName { get; set; }
    public PaymentStatus? PaymentStatus { get; set; }
}
