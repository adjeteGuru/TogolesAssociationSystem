using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Application.DTOs;

public class UpdateUnpaidMemberContributionStatusDto
{
    public Guid MembershipContributionId { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public long? Amount { get; set; }
    public string? Currency { get; set; }
    public DateTime DateOfContribution { get; set; }
}
