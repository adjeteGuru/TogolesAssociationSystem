using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.Models;

public class Member : BaseEntity
{
    [Required(ErrorMessage = "Title is required.")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "FirstName is required.")]
    public string? FirstName { get; set; }
    [Required]
    public string? LastName { get; set; }
    [Required]
    public string? Telephone { get; set; }
    [Required]
    public string? Address { get; set; }
    [Required]
    public string? Postcode { get; set; }
    [Required]
    public string? City { get; set; }
    [Required]
    public DateTime? DateOfBirth { get; set; }
    [Required]
    public bool IsActive { get; set; } = true;
    public bool IsEligibleToClaim { get; set; } = true;
    public bool IsAdmin { get; set; } = false;
    public string? NextOfKin { get; set; }
    [Required]
    public string? Email { get; set; }
    [Required]
    public string? NextOfKinContact { get; set; }
    [Required]
    public string? Relationship { get; set; }
    [Required]
    public int TotalClaimRemain { get; set; }
    public DateTime? MembershipDate { get; set; }
    public List<Claim>? Claims { get; set; }
    public List<MembershipContribution>? Memberships { get; set; }
    public Member()
    {
        Memberships = new List<MembershipContribution>();
        Claims = new List<Claim>();
    }
}
