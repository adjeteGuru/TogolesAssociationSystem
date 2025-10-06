using System.ComponentModel.DataAnnotations;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Core.DTOs;

public class MemberUpdateDto
{
    public Guid Id { get; set; }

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
    //public DateTime? DateOfBirth { get; set; }
    public bool IsActive { get; set; } = true;
    //public bool IsEligibleToClaim { get; set; } = true;
    //public bool IsAdmin { get; set; } = false;

    [MaxLength(100)]
    public string? NextOfKin { get; set; }

    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? NextOfKinContact { get; set; }

    [MaxLength(20)]
    public string? Relationship { get; set; }
    //public int TotalClaimRemain { get; set; } = 2;
    //public DateTime? MembershipDate { get; set; }
    //public ICollection<Claim?> Claims { get; set; } = [];
    //public ICollection<MembershipContribution?> Memberships { get; set; } = [];
    //public Guid Id { get; set; }
    //[Required(ErrorMessage = "Title is required")]
    //public string? Title { get; set; }
    //[Required(ErrorMessage = "First name is required")]
    //public string? FirstName { get; set; }
    //[Required(ErrorMessage = "Last name is required")]
    //public string? LastName { get; set; }
    //[Required(ErrorMessage = "Telephone number is required")]
    //public string? Telephone { get; set; }
    //[Required(ErrorMessage = "Address is required")]
    //public string? Address { get; set; }
    //[Required(ErrorMessage = "Postcode is required")]
    //public string? Postcode { get; set; }
    //[Required(ErrorMessage = "City is required")]
    //public string? City { get; set; }
    //[Required(ErrorMessage = "Date of birth is required")]
    //public DateTime? DateOfBirth { get; set; }
    //public bool IsActive { get; set; } = true;
    //public bool IsAdmin { get; set; } = false;
    //public string? Email { get; set; }
    //public bool IsEligibleToClaim { get; set; }
    //public int? TotalClaimRemain { get; set; }
    //public DateTime? MembershipDate { get; set; }
    //[Required(ErrorMessage = "Next of kin is required")]
    //public string? NextOfKin { get; set; }
    //[Required(ErrorMessage = "Next of kin contact is required")]
    //public string? NextOfKinContact { get; set; }
    //[Required(ErrorMessage = "Relationship is required")]
    //public string? Relationship { get; set; }
    //public List<MembershipContributionToUpdate>? Memberships { get; set; }
    //public List<ClaimToUpdate>? ClaimToUpdates { get; set; }
}
