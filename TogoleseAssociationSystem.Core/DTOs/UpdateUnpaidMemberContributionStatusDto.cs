namespace TogoleseSolidarity.Core.DTOs;

public class UpdateUnpaidMemberContributionStatusDto
{
    public Guid MembershipContributionId { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public long? Amount { get; set; }
}
