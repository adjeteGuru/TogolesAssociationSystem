using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Entities;


public class Claim() : BaseEntity
{
    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public ClaimType ClaimType { get; set; }

    [MaxLength(100)]
    public string? NextOfKinName { get; set; }

    [MaxLength(20)]
    public string? NextOfKinContact { get; set; }
    public DateTime? ClaimDate { get; set; } = DateTime.Today;
    public Guid MemberId { get; set; }
}
