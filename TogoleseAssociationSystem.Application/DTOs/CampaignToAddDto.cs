using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class CampaignToAddDto
{
    public string? CampaignName { get; set; }
    public DateTime StartDate { get; set; }
    public string? Description { get; set; }
    public decimal? Amount { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? EventDate { get; set; }
    public ClaimType ClaimType { get; set; }
    public Status Status { get; set; }
    public string? FullName { get; set; }
}
