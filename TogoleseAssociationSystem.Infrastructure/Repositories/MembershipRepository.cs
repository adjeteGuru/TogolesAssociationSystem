using System.Data;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MembershipRepository(AppDbContext dbContext) : IMembershipRepository
{
    public async Task<bool> RecordEventPaymentAsync(Contribution payment, CancellationToken cancellationToken)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        Campaign? campaign = await dbContext.Campaigns.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == payment.CampaignId, cancellationToken);
        Member? member = await dbContext.Members.AsNoTracking()
            .SingleOrDefaultAsync(m => m.Id == payment.MemberId && m.IsActive, cancellationToken);
        if (campaign?.ClaimType != ClaimType.Event || !campaign.EventDate.HasValue || !campaign.Amount.HasValue ||
            member?.MembershipDate is null || member.MembershipDate.Value.Date >= campaign.EventDate.Value.Date ||
            payment.Amount != campaign.Amount.Value * 100 || payment.PaymentStatus != PaymentStatus.Paid ||
            !string.Equals(payment.Currency, "GBP", StringComparison.OrdinalIgnoreCase))
            return false;

        Contribution? existing = await dbContext.Contributions.SingleOrDefaultAsync(c => c.Id == payment.Id, cancellationToken);
        if (existing is not null)
        {
            await dbContext.Entry(existing).ReloadAsync(cancellationToken);
            if (dbContext.Entry(existing).State == EntityState.Detached ||
                existing.MemberId != payment.MemberId || existing.CampaignId != payment.CampaignId)
                return false;
        }
        bool alreadyPaid = await dbContext.Contributions.AnyAsync(c =>
            c.MemberId == payment.MemberId && c.CampaignId == payment.CampaignId &&
            c.Id != payment.Id && c.PaymentStatus == PaymentStatus.Paid, cancellationToken);
        if (alreadyPaid) return false;

        if (existing is null)
            dbContext.Contributions.Add(payment);
        else if (existing.PaymentStatus != PaymentStatus.Paid)
        {
            existing.PaymentStatus = PaymentStatus.Paid;
            existing.Amount = payment.Amount;
            existing.Currency = payment.Currency;
            existing.DateOfContribution = payment.DateOfContribution;
        }
        else if (existing.Amount != payment.Amount)
            return false;

        await dbContext.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task CreateMembership(Contribution membership)
    {
        if (membership is null)
        {
            return;
        }
        await dbContext.Contributions.AddAsync(membership);

        await SaveChangesAsync();
    }

    public async Task UpdateMembershipAsync(Contribution membership)
    {
        if (membership is null)
        {
            return;
        }

        dbContext.Contributions.Update(membership);
        await SaveChangesAsync();
    }

    public async Task<IEnumerable<Contribution>> GetContributionsAsync()
    {
        return await dbContext.Contributions.ToListAsync();
    }


    public async Task<IEnumerable<Contribution>> GetMemberContributionsByIdAsync(Guid memberId)
    {
        if (memberId == Guid.Empty) return [];

        var member = await dbContext.Members
            .Where(x => x.Id == memberId && x.IsActive)
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .FirstOrDefaultAsync();
        if (member is null)
        {
            return [];
        }
        return await dbContext.Contributions.Where(x => x.MemberId.Equals(member.Id)).ToListAsync();
    }

    public async Task<Contribution?> GetMembershipByIdAsync(Guid id)
    {
        return await dbContext.Contributions.FindAsync(id);
    }

    public async Task<bool> HasUnpaidMembershipsAsync(Guid memberId)
    {
        return await dbContext.Contributions
                  .AnyAsync(c => c.MemberId == memberId && c.PaymentStatus == PaymentStatus.Unpaid);
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        Contribution? contribution = await dbContext.Contributions.FindAsync(contributionId);
        if (contribution != null)
        {
            contribution.PaymentStatus = PaymentStatus.Paid;
            await dbContext.SaveChangesAsync();
        }
    }

    public async Task<int> RemoveUnpaidMembershipsAsync(Guid memberId)
    {
        // Fetch member with their memberships
        var member = await dbContext.Members
            .Include(m => m.Memberships)
            .ThenInclude(c => c.Campaign)
            .FirstOrDefaultAsync(m => m.Id == memberId);

        if (member == null)
        {
            //_logger.LogWarning("Member not found: {MemberId}", memberId);
            return 0;
        }

        // Find all unpaid contributions
        var unpaidMemberships = member.Memberships
            .Where(m => m != null && m.PaymentStatus == PaymentStatus.Unpaid)
            .ToList();

        if (unpaidMemberships.Count == 0)
        {
            //_logger.LogInformation("No unpaid memberships found for member: {MemberId}", memberId);
            return 0;
        }

        // Log details before removal
        foreach (var unpaid in unpaidMemberships)
        {
            //_logger.LogInformation(
            //"Removing unpaid membership - MemberId: {MemberId}, CampaignId: {CampaignId}, CampaignName: {CampaignName}, ContributionId: {ContributionId}",
            //memberId,
            //unpaid?.CampaignId,
            //unpaid?.Campaign?.CampaignName ?? "Unknown",
            //unpaid?.Id);
        }

        // Remove unpaid contributions from database
        dbContext.Contributions.RemoveRange(unpaidMemberships!);

        var removedCount = await dbContext.SaveChangesAsync();

        //_logger.LogInformation(
        //"Successfully removed {Count} unpaid membership(s) for member: {MemberId}",
        //removedCount,
        //memberId);

        return removedCount;
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }
}
