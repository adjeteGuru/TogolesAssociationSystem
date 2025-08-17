using System.ComponentModel.DataAnnotations;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.DTOs;

public class ClaimToAdd
{
    [Required(ErrorMessage = "Name is required")]
    public string? Name { get; set; }
    [Required(ErrorMessage = "Claim type is required")]
    public string? Description { get; set; }
    public Guid MemberId { get; set; }
    public ClaimType ClaimType { get; set; }
    [Required(ErrorMessage = "Next of kin name is required")]
    public string? NextOfKinName { get; set; }
    [Required(ErrorMessage = "Next of kin contact is required")]
    public string? NextOfKinContact { get; set; }
    public DateTime? ClaimDate { get; set; } = DateTime.Today;
    [Required(ErrorMessage = "Member first name is required")]
    public string? MemberFirstName { get; set; }
    [Required(ErrorMessage = "Member last name is required")]
    public string? MemberLastName { get; set; }

}
