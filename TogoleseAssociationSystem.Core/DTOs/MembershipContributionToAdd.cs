using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class MembershipContributionToAdd
{

    [Required(ErrorMessage = "Contribution Name is required.")]
    public string? ContributionName { get; set; }

    [Required(ErrorMessage = "Amount is required.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Date of Contribution is required.")]
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }

    [Required(ErrorMessage = "Member FirstName is required.")]
    public string? MemberFirstName { get; set; }

    [Required(ErrorMessage = "Member LastName is required.")]
    public string? MemberLastName { get; set; }
}
