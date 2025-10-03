using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class ContributionPurposeRepository(AppDbContext dbContext) : IContributionPurposeRepository
{
    public async Task<bool> CanClosePurpose(Guid purposeId)
    {
        var purpose = await dbContext.ContributionPurposes
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);

        if (purpose == null)
            return false;

        var unpaidContributions = purpose.Contributions
            .Where(c => c.PaymentStatus != PaymentStatus.Completed)
            .ToList();

        if (unpaidContributions.Count != 0)
        {
            foreach (var unpaid in unpaidContributions)
            {
                var log = new UnpaidContributionLog
                {
                    Id = Guid.NewGuid(),
                    MemberId = unpaid.MemberId,
                    ContributionPurposeId = purposeId
                };

                await dbContext.UnpaidContributionLogs.AddAsync(log);
            }
            await dbContext.SaveChangesAsync();
        }

        return true;
    }

    public async Task OpenNewPurpose(ContributionPurpose contributionPurpose)
    {
        if (await PurposeNewEntryExistsCheck(contributionPurpose.PurposeName))
            throw new InvalidOperationException("A purpose with the same name is already open.");

        var memberIds = await GetAllMembersIds();

        var newContributionPurpose = new ContributionPurpose
        {
            PurposeName = contributionPurpose.PurposeName,
            Description = contributionPurpose.Description,
            StartDate = contributionPurpose.StartDate,
            Status = Status.Opened,
            Contributions = memberIds.Select(memberId => new MembershipContribution
            {
                ContributionPurposeId = contributionPurpose.Id,
                DateOfContribution = null,
                Amount = 0,
                MemberId = memberId,
                PaymentStatus = PaymentStatus.Unpaid
            }).ToList()
        };

        await dbContext.ContributionPurposes.AddAsync(newContributionPurpose);
        await SaveChangesAsync();
    }

    public Task RecordMemberPayment(Guid purposeId, Guid memberId, long amount, string currency, DateTime date)
    {
        throw new NotImplementedException();
    }

    public Task RegisterMember(Guid memberId)
    {
        throw new NotImplementedException();
    }

    public async Task<IEnumerable<ContributionPurpose>> GetAllContributionPurposes()
    {
        var purposes = await dbContext.ContributionPurposes
            .Where(x => x.Status != Status.Closed)
            .Include(p => p.Contributions)
            .AsNoTracking()
            .ToListAsync();
        return purposes;
    }

    public Task<IEnumerable<MembershipContribution>> GetMemberContributionHistory(Guid memberId)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }

    private async Task<bool> PurposeNewEntryExistsCheck(string purposeName)
    {
        return await dbContext.ContributionPurposes
            .AnyAsync(p => p.Status == Status.Opened && p.PurposeName == purposeName);
    }


    private async Task<List<Guid>> GetAllMembersIds()
    {
        return await dbContext.Members
            .Select(m => m.Id)
            .ToListAsync();
    }

    public async Task<ContributionPurpose> GetPurpose(Guid purposeId)
    {
        return await dbContext.ContributionPurposes
            .Include(p => p.Contributions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == purposeId) ?? throw new InvalidOperationException("Purpose not found.");
    }

    public async Task ClosePurpose(Guid purposeId)
    {
        var purpose = await dbContext.ContributionPurposes
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened) ?? throw new InvalidOperationException("Purpose not found or not open.");
        purpose.Status = Status.Closed;
        purpose.EndDate = DateTime.UtcNow;

        await SaveChangesAsync();
    }

    //deprecated
    public async Task UpdateStatusAsync(ContributionPurpose purpose)
    {
        var existingPurpose = await dbContext.ContributionPurposes
            .FirstOrDefaultAsync(p => p.Id == purpose.Id)
            ?? throw new InvalidOperationException("Purpose not found.");

        existingPurpose.PurposeName = purpose.PurposeName;
        existingPurpose.Description = purpose.Description;
        existingPurpose.Status = purpose.Status;
        existingPurpose.StartDate = purpose.StartDate;
        existingPurpose.EndDate = purpose.EndDate;

        await SaveChangesAsync();
    }
}
