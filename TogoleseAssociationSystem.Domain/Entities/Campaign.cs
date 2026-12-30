namespace TogoleseSolidarity.Domain.Entities;

public class Campaign : BaseEntity
{
    public string CampaignName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? BeneficiaryName { get; set; }
    public decimal? Amount { get; set; }
    public ClaimType ClaimType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime? EventDate { get; set; }
    public Status Status { get; set; }

    public ICollection<Contribution>? Contributions { get; set; } = [];
}
