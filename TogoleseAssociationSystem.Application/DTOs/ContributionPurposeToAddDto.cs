using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class ContributionPurposeToAddDto
{
    public string? PurposeName { get; set; }
    public DateTime StartDate { get; set; }
    public string? Description { get; set; }

    public DateTime? EndDate { get; set; }

    public Status Status { get; set; }

    public List<MembershipContributionToAdd>? Contributions { get; set; } = [];
}
