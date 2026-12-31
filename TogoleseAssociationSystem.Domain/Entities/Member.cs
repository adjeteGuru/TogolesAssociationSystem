using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Domain.Entities;

public class Member : BaseEntity
{
    public bool SharesNextOfKinContact { get; set; }
    [MaxLength(5)]
    public string? Title { get; set; }

    [Required]
    [MaxLength(50)]
    public string? FirstName { get; set; }

    [Required]
    [MaxLength(50)]
    public string? LastName { get; set; }

    [MaxLength(20)]
    public string? Telephone { get; set; }

    [MaxLength(100)]
    public string? Address { get; set; }

    [MaxLength(20)]
    public string? Postcode { get; set; }

    [MaxLength(50)]
    public string? City { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsEligibleToClaim { get; set; } = true;
    public bool IsAdmin { get; set; } = false;

    [MaxLength(100)]
    public string? NextOfKin { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? NextOfKinContact { get; set; }

    [MaxLength(20)]
    public string? Relationship { get; set; }
    public int TotalClaimRemain { get; set; } = 2;
    public DateTime? MembershipDate { get; set; }

    public string? PasswordHash { get; set; }
    public bool MustChangePassword { get; set; }
    public DateTime? TemporaryPasswordExpiresAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockoutEnd { get; set; }
    public string FullName 
    {
        get
        {
            return $"{FirstName} {LastName}";
        }
    }
    public decimal TotalContributions { get; set; }
    public ICollection<Claim?> Claims { get; set; } = [];
    public ICollection<Contribution?> Memberships { get; set; } = [];
}
