using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class CampaignToUpdateDto
{
    public Guid Id { get; set; }
    public string? CampaignName { get; set; }
    public decimal? Amount { get; set; }
    public DateTime? StartDate { get; set; }
    public string? Description { get; set; }
    public DateTime? EndDate { get; set; }
    public Status? Status { get; set; }
}
