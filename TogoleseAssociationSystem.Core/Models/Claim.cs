using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.Models;


public class Claim : BaseEntity
{
    [Required(ErrorMessage = "Name is required.")]
    public string? Name { get; set; }
    [Required(ErrorMessage = "Description is required.")]
    public string? Description { get; set; }
    public Guid MemberId { get; set; }
    public ClaimType ClaimType { get; set; }
    [Required(ErrorMessage = "Next of kin name is required.")]
    public string? NextOfKinName { get; set; }
    [Required(ErrorMessage = "Next of kin contact is required.")]
    public string? NextOfKinContact { get; set; }
    public DateTime? ClaimDate { get; set; } = DateTime.Today;
}
