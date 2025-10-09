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
                    ContributionPurposeId = purposeId,
                    LoggedAt = DateTime.UtcNow
                };

                await dbContext.UnpaidContributionLogs.AddAsync(log);
            }
            await dbContext.SaveChangesAsync();
        }

        return true;
    }

    // Refactored: now requires memberFullName to ensure the campaign isn't already associated with that member
    public async Task OpenNewCampaignAsync(ContributionPurpose contributionPurpose, string memberFullName)
    {
        if (contributionPurpose == null)
        {
            throw new ArgumentNullException(nameof(contributionPurpose));
        }

        if (string.IsNullOrWhiteSpace(contributionPurpose.PurposeName))
            throw new ArgumentException("Purpose name must be provided on the contribution purpose.", nameof(contributionPurpose));

        if (string.IsNullOrWhiteSpace(memberFullName))
        {
            throw new ArgumentException("Member full name must be provided.", nameof(memberFullName));
        }

        var purposeNameTrimmed = contributionPurpose.PurposeName.Trim();
        var memberFullNameTrimmed = memberFullName.Trim();
        //use name
        // Check if same purpose is already associated with the provided member
        if (await CampaignExistsForMemberAsync(contributionPurpose.Id, memberFullNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already associated with the specified member.");
        }

        // Existing global check for an open campaign with the same name
        if (await CampaignExistsCheck(purposeNameTrimmed))
        {
            throw new InvalidOperationException("A purpose with the same name is already open.");
        }

        var memberIds = await GetAllMembersIds();

        var newContributionPurpose = new ContributionPurpose
        {
            PurposeName = purposeNameTrimmed,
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
    //use name
    // New overload that checks by purposeId + memberId (or fullName -> member lookup)
    public async Task<bool> CampaignExistsForMemberAsync(Guid purposeId, string fullName)
    {
        if (purposeId == Guid.Empty || string.IsNullOrWhiteSpace(fullName))
            return false;

        var nameParts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (nameParts.Length < 2) return false;
        var firstName = nameParts[0];
        var lastName = nameParts[^1];

        var member = await dbContext.Members
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.FirstName == firstName && m.LastName == lastName);

        if (member == null) return false;

        return await dbContext.MembershipContributions
            .AsNoTracking()
            .AnyAsync(c => c.ContributionPurposeId == purposeId && c.MemberId == member.Id);
    }

    //public async Task<ContributionPurpose> GetByNamesAsync(string purposeName, string fullName)
    //{
    //    var purposeNameTrimmed = purposeName?.Trim();
    //    var fullNameTrimmed = fullName?.Trim();

    //    if (string.IsNullOrWhiteSpace(purposeNameTrimmed))
    //        throw new ArgumentException("Purpose name must be provided.", nameof(purposeName));

    //    if (string.IsNullOrWhiteSpace(fullNameTrimmed))
    //        throw new ArgumentException("Full name must be provided.", nameof(fullName));

    //    var purpose = await dbContext.ContributionPurposes
    //       .Where(p => p.PurposeName == purposeNameTrimmed)
    //       .Include(p => p.Contributions)
    //       .AsNoTracking()
    //       .FirstOrDefaultAsync(p => p.PurposeName == purposeNameTrimmed);

    //    if (purpose == null)
    //        throw new InvalidOperationException("Purpose not found.");

    //    var membershipContributions = await dbContext.MembershipContributions
    //        .AsNoTracking()
    //        .Where(x => x.ContributionPurposeId == purpose.Id)
    //        .ToListAsync();

    //    // with full name split into first and last name
    //    var nameParts = fullNameTrimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    //    if (nameParts.Length < 2)
    //        throw new ArgumentException("Full name must include at least first and last name.", nameof(fullName));

    //    var firstName = nameParts[0];
    //    var lastName = nameParts[^1]; // Last element
    //    var member = await dbContext.Members
    //        .AsNoTracking()
    //        .FirstOrDefaultAsync(m => m.FirstName == firstName && m.LastName == lastName);

    //    if (member == null)
    //        throw new InvalidOperationException("Member not found.");

    //    purpose.Contributions = membershipContributions.Where(c => c.MemberId == member.Id).ToList();

    //    return purpose;
    //}
}
