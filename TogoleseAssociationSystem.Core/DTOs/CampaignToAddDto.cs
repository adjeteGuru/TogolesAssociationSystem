using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class CampaignToAddDto : IValidatableObject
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
    public DateTime? EventDate { get; set; }
    public Status Status { get; set; }

    public string? FullName { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ClaimType != ClaimType.Event && string.IsNullOrWhiteSpace(FullName))
            yield return new ValidationResult("Member full name is required.", [nameof(FullName)]);
        if (ClaimType == ClaimType.Event && !EventDate.HasValue)
            yield return new ValidationResult("Celebration date is required.", [nameof(EventDate)]);
    }
}
