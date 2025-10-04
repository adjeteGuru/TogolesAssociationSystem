namespace TogoleseSolidarity.Core.DTOs;

public class UnpaidContributionLogDto
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid ContributionPurposeId { get; set; }
    public DateTime LoggedAt { get; set; } = DateTime.UtcNow;
    public string? Note { get; set; }
}
