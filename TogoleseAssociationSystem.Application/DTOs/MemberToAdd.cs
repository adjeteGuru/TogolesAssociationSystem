namespace TogoleseSolidarity.Application.DTOs;

public class MemberToAdd
{
    public string? Title { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Telephone { get; set; }
    public string? Address { get; set; }
    public string? Postcode { get; set; }
    public string? City { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsAdmin { get; set; } = false;
    public bool IsEligibleToClaim { get; set; } = true;
    public DateTime? MembershipDate { get; set; }
    public string? NextOfKin { get; set; }
    public string? Email { get; set; } = string.Empty;
    public string? Relationship { get; set; }
    public string? NextOfKinContact { get; set; }
    public int TotalClaimRemain { get; set; } = 2;
    public List<MembershipContributionToAdd>? Memberships { get; set; }
    public List<ClaimToAdd>? Claims { get; set; }
    public MemberToAdd()
    {
        Memberships = new List<MembershipContributionToAdd>();
        Claims = new List<ClaimToAdd>();
    }
}
