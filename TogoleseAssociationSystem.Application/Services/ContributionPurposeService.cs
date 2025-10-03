using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class ContributionPurposeService(IContributionPurposeRepository purposeRepository) : IContributionPurposeService
{

    public async Task<IEnumerable<ContributionPurpose>> GetAllPurposes()
    {
        return await purposeRepository.GetAllContributionPurposes();
    }

    public Task RegisterMember(Guid memberId)
    {
        throw new NotImplementedException();
    }

    public async Task OpenNewPurpose(ContributionPurpose contributionPurpose)
    {
        await purposeRepository.OpenNewPurpose(contributionPurpose);
    }

    public async Task RecordMemberPayment(Guid purposeId, Guid memberId, long amount, string currency, DateTime date)
    {
        //var purpose = purposes.FirstOrDefault(p => p.Id == purposeId && p.IsOpen);
        //if (purpose == null)
        //    throw new InvalidOperationException("Purpose not found or not open.");

        //var contribution = purpose.Contributions.FirstOrDefault(c => c.MemberId == memberId);
        //if (contribution == null)
        //    throw new InvalidOperationException("Member not found in this purpose.");

        //contribution.Amount = amount;
        //contribution.Currency = currency;
        //contribution.DateOfContribution = date;
        //contribution.PaymentStatus = PaymentStatus.Paid;
        throw new NotImplementedException();
    }

    public async Task<bool> CanClosePurpose(Guid purposeId)
    {
        return await purposeRepository.CanClosePurpose(purposeId);
    }

    public async Task ClosePurpose(Guid purposeId)
    {
        if (!await CanClosePurpose(purposeId))
            throw new InvalidOperationException("Not all members have paid.");

        await purposeRepository.ClosePurpose(purposeId);
    }

    public async Task<IEnumerable<MembershipContribution>> GetMemberContributionHistory(Guid memberId)
    {
        //return _purposes
        //    .SelectMany(p => p.Contributions
        //        .Where(c => c.MemberId == memberId)
        //        .Select(c =>
        //        {
        //            c.ContributionName = p.PurposeName;
        //            return c;
        //        }));
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<ContributionPurpose>> GetAllContributionPurposes()
    {
        return await purposeRepository.GetAllContributionPurposes();
    }

    public async Task<ContributionPurpose> GetPurpose(Guid purposeId)
    {
        return await purposeRepository.GetPurpose(purposeId);
    }

    public async Task UpdateStatusAsync(ContributionPurpose purpose)
    {
       await purposeRepository.UpdateStatusAsync(purpose);
    }
}
