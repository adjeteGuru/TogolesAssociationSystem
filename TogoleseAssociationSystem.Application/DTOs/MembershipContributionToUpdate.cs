namespace TogoleseSolidarity.Application.DTOs;

public class MembershipContributionToUpdate
{
    public Guid Id { get; set; }
    public string ContributionName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string? ClientSecret { get; set; }
}
