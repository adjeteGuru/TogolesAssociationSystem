using System.Data;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class CampaignRepository(AppDbContext dbContext) : ICampaignRepository
{
    public async Task<bool> EventCampaignsEnabledAsync(CancellationToken cancellationToken) =>
        (await dbContext.CommunityFeatures.SingleAsync(f => f.Id == 1, cancellationToken)).EventCampaignsEnabled;

    public async Task SetEventCampaignsEnabledAsync(bool enabled, CancellationToken cancellationToken)
    {
        CommunityFeatures features = await dbContext.CommunityFeatures.SingleAsync(f => f.Id == 1, cancellationToken);
        features.EventCampaignsEnabled = enabled;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> OpenEventCampaignAsync(Campaign campaign, CancellationToken cancellationToken)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        if (!await EventCampaignsEnabledAsync(cancellationToken)) return false;
        if (await dbContext.Campaigns.AnyAsync(c => c.Status == Status.Opened && c.CampaignName == campaign.CampaignName, cancellationToken))
            return false;
        campaign.Id = Guid.NewGuid();
        campaign.Status = Status.Opened;
        dbContext.Campaigns.Add(campaign);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> CanCloseCampaignAsync(Guid purposeId)
    {
        Campaign? campaign = await dbContext.Campaigns
            .Include(p => p.Contributions)
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);

        if (campaign == null)
            return false;

        if (campaign.ClaimType == ClaimType.Event)
            return true;

        List<Guid> eligibleMemberIds = await dbContext.Members
            .Where(m => m.MembershipDate.HasValue && m.MembershipDate.Value.Date <= campaign.StartDate.Date)
            .Select(m => m.Id)
            .ToListAsync();
        HashSet<Guid> eligibleMemberIdSet = eligibleMemberIds.ToHashSet();

        List<Contribution> unpaidContributions = (campaign.Contributions ?? Enumerable.Empty<Contribution>())
            .Where(c => c.MemberId.HasValue && c.PaymentStatus != PaymentStatus.Paid && eligibleMemberIdSet.Contains(c.MemberId.Value))
            .ToList();

        if (unpaidContributions.Count != 0)
        {
            foreach (Contribution? unpaid in unpaidContributions)
            {
                UnpaidContributionLog log = new UnpaidContributionLog
                {
                    Id = Guid.NewGuid(),
                    MemberId = unpaid.MemberId!.Value,
                    CampaignId = purposeId,
                    LoggedAt = DateTime.UtcNow
                };

                await dbContext.UnpaidContributionLogs.AddAsync(log);
            }
            await dbContext.SaveChangesAsync();
        }

        List<Member> members = await dbContext.Members
            .Where(m => m.IsActive && m.MembershipDate.HasValue && m.MembershipDate.Value.Date <= campaign.StartDate.Date)
            .Include(m => m.Memberships)
            .AsSplitQuery()
            .ToListAsync();

        foreach (Member? member in members)
        {
            bool hasNotContribution = campaign.Contributions?.Any(c => c.MemberId == member.Id && c.PaymentStatus != PaymentStatus.Paid) ?? false;
            if (!hasNotContribution)
            {
                UnpaidContributionLog log = new UnpaidContributionLog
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
        ArgumentNullException.ThrowIfNull(contributionPurpose);

        if (string.IsNullOrWhiteSpace(contributionPurpose.CampaignName))
            throw new ArgumentException("Purpose name must be provided on the contribution purpose.", nameof(contributionPurpose));

        if (string.IsNullOrWhiteSpace(memberFullName))
        {
            throw new ArgumentException("Member full name must be provided.", nameof(memberFullName));
        }

        string purposeNameTrimmed = contributionPurpose.CampaignName.Trim();
        string memberFullNameTrimmed = memberFullName.Trim();

        if (await CampaignExistsForMemberAsync(contributionPurpose.Id, memberFullNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already associated with the specified member.");
        }

        if (await CampaignExistsCheck(purposeNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already open.");
        }

        Campaign newContributionPurpose = new Campaign
        {
            Id = contributionPurpose.Id,
            CampaignName = purposeNameTrimmed,
            Description = contributionPurpose.Description,
            Amount = contributionPurpose.Amount,
            StartDate = contributionPurpose.StartDate,
            EndDate = contributionPurpose.EndDate,
            ClaimType = contributionPurpose.ClaimType,
            Status = Status.Opened,
            Contributions = []
        };

        await dbContext.Campaigns.AddAsync(newContributionPurpose);
        await SaveChangesAsync();
    }

    public async Task<IEnumerable<Campaign>> GetAllClosedCampaignsAsync()
    {
        List<Campaign> closedCampaigns = await dbContext.Campaigns
            .Where(x => x.Status == Status.Closed)
            .Include(p => p.Contributions)
            .AsNoTracking()
            .ToListAsync();
        return closedCampaigns;
    }

    public async Task<IEnumerable<Campaign>> GetAllOpenedCampaignsAsync()
    {
        List<Campaign> openedCampaigns = await dbContext.Campaigns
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

    public async Task<Campaign> GetCampaignByIdAsync(Guid purposeId)
    {
        return await dbContext.Campaigns
            .Include(p => p.Contributions)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == purposeId) ?? throw new InvalidOperationException("Purpose not found.");
    }

    public async Task CloseCampaignByIdAsync(Guid purposeId)
    {
        Campaign? purpose = await dbContext.Campaigns
            .FirstOrDefaultAsync(p => p.Id == purposeId && p.Status == Status.Opened);
        if (purpose == null)
            throw new InvalidOperationException("Purpose not found or not open.");

        purpose.Status = Status.Closed;
        purpose.EndDate = DateTime.UtcNow;

        await SaveChangesAsync();
    }

    public async Task<IEnumerable<UnpaidContributionLog>> FetchUnpaidContributionLogs()
    {
        List<UnpaidContributionLog> logs = await dbContext.UnpaidContributionLogs
             .AsNoTracking()
             .ToListAsync();
        return logs;
    }

    public async Task RemoveUnpaidContributionLogAsync(Guid memberId, Guid contributionPurposeId)
    {
        UnpaidContributionLog? log = await dbContext.UnpaidContributionLogs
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

        string[] nameParts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2) return false;

        string firstName = nameParts[0].Trim();
        string lastName = nameParts[^1].Trim();

        string firstNameNorm = firstName.ToLowerInvariant();
        string lastNameNorm = lastName.ToLowerInvariant();

        Member? member = await dbContext.Members
            .AsNoTracking()
            .FirstOrDefaultAsync(m =>
                m.FirstName != null && m.LastName != null &&
                m.FirstName.ToLower() == firstNameNorm &&
                m.LastName.ToLower() == lastNameNorm);

        if (member == null) return false;

        bool existsForMember = await dbContext.Campaigns
            .AnyAsync(p => p.Id == purposeId && p.Contributions != null && p.Contributions.Any(c => c.MemberId == member.Id));

        return existsForMember;
    }
}
