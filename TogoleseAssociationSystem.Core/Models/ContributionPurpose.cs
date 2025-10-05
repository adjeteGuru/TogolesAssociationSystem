namespace TogoleseSolidarity.Core.Models;

public class ContributionPurpose : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Status Status { get; set; }

    public ICollection<MembershipContribution>? Contributions { get; set; } = [];
}
