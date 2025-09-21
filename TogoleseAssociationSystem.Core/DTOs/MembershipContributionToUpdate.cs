namespace TogoleseSolidarity.Core.DTOs;

public class MembershipContributionToUpdate
{
    public Guid Id { get; set; }
    public string? ContributionName { get; set; }
    public long Amount { get; set; }
    public DateTime? DateOfContribution { get; set; }
    public Guid MemberId { get; set; }
    public string? MemberName { get; set; }
}
