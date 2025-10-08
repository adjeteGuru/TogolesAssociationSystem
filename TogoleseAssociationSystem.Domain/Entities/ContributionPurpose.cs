namespace TogoleseSolidarity.Domain.Entities;

public class ContributionPurpose : BaseEntity
{
    public string PurposeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ClaimType ClaimType { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Status Status { get; set; }

    public ICollection<MembershipContribution>? Contributions { get; set; } = [];
}
