namespace TogoleseSolidarity.Domain.Entities;

public record CampaignListResponse
{
    public required IEnumerable<Campaign> Campaigns { get; init; }
    public long TotalContributions { get; init; }
    //public decimal TotalContributions { get; init; }
}
