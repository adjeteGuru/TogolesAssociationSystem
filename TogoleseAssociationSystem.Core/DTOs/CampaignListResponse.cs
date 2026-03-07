namespace TogoleseSolidarity.Core.DTOs;

public record CampaignListResponse
{
    public required IEnumerable<CampaignReadDto> Campaigns { get; init; }
    public long TotalContributions { get; init; }
    //public decimal TotalContributions { get; init; }
}
