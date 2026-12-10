using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class CampaignToAddDto
{
    [Required(ErrorMessage = "Name is required")]
    public string? CampaignName { get; set; }

    [Required(ErrorMessage = "Start date is required")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required(ErrorMessage = "Description is required")]
    public string? Description { get; set; }
    public ClaimType ClaimType { get; set; }
    [Required(ErrorMessage = "Amount is required")]
    public decimal? Amount { get; set; }
    public DateTime? EndDate { get; set; }
    public Status Status { get; set; }

    [Required(ErrorMessage = "member Fullname is required")]
    public string? FullName { get; set; }
}
