using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class ContributionPurposeReadDto
{
    public Guid Id { get; set; }
    public string? PurposeName { get; set; }
    public DateTime StartDate { get; set; }
    public string? Description { get; set; }
    public ClaimType ClaimType { get; set; }
    public DateTime? EndDate { get; set; }
    public Status Status { get; set; }

    public List<MembershipContributionReadDto>? Contributions { get; set; } = [];
}
