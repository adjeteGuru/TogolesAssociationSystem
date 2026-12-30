using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class CampaignReadDto
{
    public Guid Id { get; set; }
    public string? CampaignName { get; set; }
    public string? BeneficiaryName { get; set; }
    public decimal? Amount { get; set; }
    public DateTime StartDate { get; set; }
    public string? Description { get; set; }
    public ClaimType ClaimType { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? EventDate { get; set; }
    public Status Status { get; set; }
    public long TotalContributions { get; set; }

    public List<ContributionReadDto>? Contributions { get; set; } = [];
}
