using System.ComponentModel.DataAnnotations;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.DTOs;

public class MembershipContributionToAdd
{

    [Required(ErrorMessage = "Contribution name is required.")]
    public string? ContributionName { get; set; }

    [Required(ErrorMessage = "Amount is required.")]
    public long? Amount { get; set; }
    public string? Currency { get; set; } = "GBP";

    [Required(ErrorMessage = "Date of Contribution is required.")]
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }

    [Required(ErrorMessage = "Member first name is required.")]
    public string? MemberFirstName { get; set; }

    [Required(ErrorMessage = "Member last name is required.")]
    public string? MemberLastName { get; set; }

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

   // public string PaymentIntentId { get; set; } = string.Empty;
}
