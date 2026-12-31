using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class MemberToAdd
{
    public Guid? SelectedNextOfKinId { get; set; }
    [Required(ErrorMessage = "Title is required")]
    public string? Title { get; set; }

    [Required(ErrorMessage = "First name is required")]
    public string? FirstName { get; set; }

    [Required(ErrorMessage = "Last name is required")]
    public string? LastName { get; set; }

    [Required(ErrorMessage = "Telephone is required")]
    public string? Telephone { get; set; }

    [Required(ErrorMessage = "Address is required")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "Postcode is required")]
    public string? Postcode { get; set; }

    [Required(ErrorMessage = "City is required")]
    public string? City { get; set; }

    //[Required(ErrorMessage ="Date of birth is required")]
    //public DateTime? DateOfBirth { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAdmin { get; set; } = false;
    public bool IsEligibleToClaim { get; set; } = true;

    [Required(ErrorMessage = "Date joined is required")]
    public DateTime? MembershipDate { get; set; }

    [Required(ErrorMessage = "Next of kin name is required")]
    public string? NextOfKin { get; set; }

    [Required(ErrorMessage = "Email is required")]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Next of kin relation is required")]
    public string? Relationship { get; set; }

    [Required(ErrorMessage = "Next of kin contact is required")]
    public string? NextOfKinContact { get; set; }

    public int TotalClaimRemain { get; set; } = 2;
    public List<ContributionToAdd>? Memberships { get; set; }
    public List<ClaimToAdd> Claims { get; set; }
    public MemberToAdd()
    {
        Memberships = new List<ContributionToAdd>();
        Claims = new List<ClaimToAdd>();

    }
}
