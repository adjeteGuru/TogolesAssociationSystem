namespace TogoleseSolidarity.Application.DTOs;

public class MemberRead
{
    public bool SharesNextOfKinContact { get; set; }
    public Guid Id { get; set; }
    public string? Title { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Telephone { get; set; }
    public string? Address { get; set; }
    public string? Postcode { get; set; }
    public string? City { get; set; }
    //public DateTime? DateOfBirth { get; set; }
    public bool IsAdmin { get; set; } = false;
    public bool IsActive { get; set; }
    public bool IsEligibleToClaim { get; set; }
    public DateTime? MembershipDate { get; set; }
    public string? NextOfKin { get; set; }
    public string? Email { get; set; }
    public string? NextOfKinContact { get; set; }
    public string? Relationship { get; set; }
    public int? TotalClaimRemain { get; set; }
    public string FullName => $"{FirstName} {LastName}";
    public decimal TotalContributions { get; set; }
    public ICollection<ContributionReadDto>? Memberships { get; set; } = [];
    public ICollection<ClaimReadDto>? Claims { get; set; } = [];
}
