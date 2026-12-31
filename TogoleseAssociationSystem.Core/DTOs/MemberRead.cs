using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class MemberRead
{
    public bool SharesNextOfKinContact { get; set; }
    public Guid Id { get; set; }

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

    //[Required(ErrorMessage = "Date of birth is required")]
    //public DateTime? DateOfBirth { get; set; }
    public bool IsActive { get; set; }
    public bool IsAdmin { get; set; } = false;
    public bool IsEligibleToClaim { get; set; }

    [Required(ErrorMessage = "Date joined is required")]
    public DateTime? MembershipDate { get; set; }
    [Required(ErrorMessage = "Next of kin name is required")]
    public string? NextOfKin { get; set; }
    [EmailAddress(ErrorMessage = "Invalid email address format")]
    public string? Email { get; set; }
    [Required(ErrorMessage = "Next of kin contact is required")]
    public string? NextOfKinContact { get; set; }
    [Required(ErrorMessage = "Relationship is required")]
    public string? Relationship { get; set; }
    public int? TotalClaimRemain { get; set; }
    public string FullName => $"{FirstName} {LastName}";
    public decimal TotalContributions { get; set; }

    public bool IsRegistrationComplete() =>
        !string.IsNullOrEmpty(Title) &&
        !string.IsNullOrEmpty(NextOfKin) &&
        !string.IsNullOrEmpty(NextOfKinContact) &&
        !string.IsNullOrEmpty(Relationship) &&
        MembershipDate.HasValue;

    // Pagination metadata
    public int TotalContributionsCount { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }

    public List<ContributionReadDto?> Memberships { get; set; }   
    public List<ClaimReadDto?> Claims { get; set; }
    public MemberRead()
    {
        Memberships = new List<ContributionReadDto?>();
        Claims = new List<ClaimReadDto?>();
    }
}
