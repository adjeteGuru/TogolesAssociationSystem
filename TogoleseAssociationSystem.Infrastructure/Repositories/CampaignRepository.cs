using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class CampaignRepository(AppDbContext dbContext) : ICampaignRepository
{
    public async Task<bool> CanCloseCampaignAsync(Guid purposeId)
    {
        var campaign = await dbContext.Campaigns
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);

        if (campaign == null)
            return false;

        var unpaidContributions = (campaign.Contributions ?? Enumerable.Empty<Contribution>())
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
                    CampaignId = purposeId,
                    LoggedAt = DateTime.UtcNow
                };

                await dbContext.UnpaidContributionLogs.AddAsync(log);
            }
            await dbContext.SaveChangesAsync();
        }

        var members = await dbContext.Members
            .Where(m => m.IsActive)
            .Include(m => m.Memberships)
            .AsSplitQuery()
            .ToListAsync();

        foreach (var member in members)
        {
            var hasNotContribution = campaign.Contributions.Any(c => c.MemberId == member.Id && c.PaymentStatus != PaymentStatus.Paid);
            if (!hasNotContribution)
            {
                var log = new UnpaidContributionLog
                {
                    Id = Guid.NewGuid(),
                    MemberId = member.Id,
                    CampaignId = purposeId,
                    LoggedAt = DateTime.UtcNow
                };
                await dbContext.UnpaidContributionLogs.AddAsync(log);
            }
        }

            return true;
    }

    public async Task OpenNewCampaignAsync(Campaign contributionPurpose, string memberFullName)
    {
        if (contributionPurpose == null)
        {
            throw new ArgumentNullException(nameof(contributionPurpose));
        }

        if (string.IsNullOrWhiteSpace(contributionPurpose.CampaignName))
            throw new ArgumentException("Purpose name must be provided on the contribution purpose.", nameof(contributionPurpose));

        if (string.IsNullOrWhiteSpace(memberFullName))
        {
            throw new ArgumentException("Member full name must be provided.", nameof(memberFullName));
        }

        var purposeNameTrimmed = contributionPurpose.CampaignName.Trim();
        var memberFullNameTrimmed = memberFullName.Trim();
        
        if (await CampaignExistsForMemberAsync(contributionPurpose.Id, memberFullNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already associated with the specified member.");
        }

        if (await CampaignExistsCheck(purposeNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already open.");
        }

        var newContributionPurpose = new Campaign
        {
            CampaignName = purposeNameTrimmed,
            Description = contributionPurpose.Description,
            StartDate = contributionPurpose.StartDate,
            EndDate = contributionPurpose.EndDate,
            ClaimType = contributionPurpose.ClaimType,
            Status = Status.Opened,
            Contributions = new List<Contribution>()
        };

        await dbContext.Campaigns.AddAsync(newContributionPurpose);
        await SaveChangesAsync();
    }

    public async Task<IEnumerable<Campaign>> GetAllClosedCampaignsAsync()
    {
        var closedCampaigns = await dbContext.Campaigns
            .Where(x => x.Status == Status.Closed)
            .Include(p => p.Contributions)
            .AsNoTracking()
            .ToListAsync();
        return closedCampaigns;
    }

    public async Task<IEnumerable<Campaign>> GetAllOpenedCampaignsAsync()
    {
        var openedCampaigns = await dbContext.Campaigns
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
        return await dbContext.Campaigns
            .AnyAsync(p => p.Status == Status.Opened && p.CampaignName == purposeName);
    }

    private async Task<List<Guid>> GetAllMembersIds()
    {
        return await dbContext.Members
            .Select(m => m.Id)
            .ToListAsync();
    }

    public async Task<Campaign> GetCampaignByIdAsync(Guid purposeId)
    {
        return await dbContext.Campaigns
            .Include(p => p.Contributions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == purposeId) ?? throw new InvalidOperationException("Purpose not found.");
    }

    public async Task CloseCampaignByIdAsync(Guid purposeId)
    {
        var purpose = await dbContext.Campaigns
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
        var log = await dbContext.UnpaidContributionLogs
            .FirstOrDefaultAsync(u => u.MemberId == memberId && u.CampaignId == contributionPurposeId);

        if (log != null)
        {
            dbContext.UnpaidContributionLogs.Remove(log);

            await SaveChangesAsync();
        }
    }
    
    public async Task<bool> CampaignExistsForMemberAsync(Guid purposeId, string fullName)
    {
        if (purposeId == Guid.Empty || string.IsNullOrWhiteSpace(fullName))
        {
            return false;
        }

        var nameParts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2) return false;

        var firstName = nameParts[0].Trim();
        var lastName = nameParts[^1].Trim();

        var firstNameNorm = firstName.ToLowerInvariant();
        var lastNameNorm = lastName.ToLowerInvariant();

        var member = await dbContext.Members
            .AsNoTracking()
            .FirstOrDefaultAsync(m =>
                m.FirstName != null && m.LastName != null &&
                m.FirstName.ToLower() == firstNameNorm &&
                m.LastName.ToLower() == lastNameNorm);

        if (member == null) return false;

        var existsForMember = await dbContext.Campaigns
            .AnyAsync(p => p.Id == purposeId && p.Contributions.Any(c => c.MemberId == member.Id));

        return existsForMember;
    }
}
