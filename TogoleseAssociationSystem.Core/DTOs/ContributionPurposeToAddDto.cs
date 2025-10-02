using System.ComponentModel.DataAnnotations;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.Core.DTOs;

public class ContributionPurposeToAddDto
{
    [Required(ErrorMessage ="Name is required")]
    public string? PurposeName { get; set; }

    [Required(ErrorMessage = "Start date is required")]
    public DateTime StartDate { get; set; } = DateTime.Today;
    public string? Description { get; set; }
    public DateTime? EndDate { get; set; }
    public Status Status { get; set; }

    public List<MembershipContributionToAdd>? Contributions { get; set; } = [];
}
