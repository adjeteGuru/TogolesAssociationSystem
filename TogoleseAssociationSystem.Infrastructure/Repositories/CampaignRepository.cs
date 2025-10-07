using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class CampaignRepository(AppDbContext dbContext) : ICampaignRepository
{
    public async Task<bool> CanCloseCampaignAsync(Guid purposeId)
    {
        var campaign = await dbContext.ContributionPurposes
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);

        if (campaign == null)
            return false;

        var unpaidContributions = (campaign.Contributions ?? Enumerable.Empty<MembershipContribution>())
            .Where(c => c.PaymentStatus != PaymentStatus.Paid)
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

    public async Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose)
    {
        if (await CampaignExistsCheck(contributionPurpose.PurposeName))
            throw new InvalidOperationException("A purpose with the same name is already open.");

        var memberIds = await GetAllMembersIds();

        var newContributionPurpose = new ContributionPurpose
        {
            PurposeName = contributionPurpose.PurposeName,
            Description = contributionPurpose.Description,
            StartDate = contributionPurpose.StartDate,
            Status = Status.Opened,
            Contributions = [.. memberIds.Select(memberId => new MembershipContribution
            {
                ContributionPurposeId = contributionPurpose.Id,
                DateOfContribution = null,
                Amount = 0,
                MemberId = memberId,
                PaymentStatus = PaymentStatus.Unpaid
            })]
        };

        await dbContext.ContributionPurposes.AddAsync(newContributionPurpose);
        await SaveChangesAsync();
    }

    public async Task<IEnumerable<ContributionPurpose>> GetAllClosedCampaignsAsync()
    {
        var closedCampaigns = await dbContext.ContributionPurposes
            .Where(x => x.Status == Status.Closed)
            .Include(p => p.Contributions)
            .AsNoTracking()
            .ToListAsync();
        return closedCampaigns;
    }

    public async Task<IEnumerable<ContributionPurpose>> GetAllOpenedCampaignsAsync()
    {
        var openedCampaigns = await dbContext.ContributionPurposes
            .Where(x => x.Status == Status.Opened)
            .Include(p => p.Contributions)
            .AsNoTracking()
            .ToListAsync();
        return openedCampaigns;
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }

    private async Task<bool> CampaignExistsCheck(string purposeName)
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

    public async Task<ContributionPurpose> GetCampaignByIdAsync(Guid purposeId)
    {
        return await dbContext.ContributionPurposes
            .Include(p => p.Contributions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == purposeId) ?? throw new InvalidOperationException("Purpose not found.");
    }

    public async Task CloseCampaignByIdAsync(Guid purposeId)
    {
        var purpose = await dbContext.ContributionPurposes
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);
        if (purpose == null)
            throw new InvalidOperationException("Purpose not found or not open.");

        purpose.Status = Status.Closed;
        purpose.EndDate = DateTime.UtcNow;

        await SaveChangesAsync();
    }

    public async Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs()
    {
        var logs = await dbContext.UnpaidContributionLogs
             .AsNoTracking()
             .ToListAsync();
        return logs;
    }

    public async Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId)
    {
        // Find the unpaid contribution log
        var log = await dbContext.UnpaidContributionLogs
            .FirstOrDefaultAsync(u => u.MemberId == memberId && u.ContributionPurposeId == contributionPurposeId);

        if (log != null)
        {
            dbContext.UnpaidContributionLogs.Remove(log);

            await SaveChangesAsync();
        }
    }
}
