using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MembershipRepository(AppDbContext dbContext) : IMembershipRepository
{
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
