using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MembershipRepository(AppDbContext dbContext) : IMembershipRepository
{
    public async Task CreateMembership(MembershipContribution membership)
    {
        if (membership is null)
        {
            return;
        }
        await dbContext.MembershipContributions.AddAsync(membership);

        await SaveChangesAsync();
    }

    public async Task<IEnumerable<MembershipContribution>> GetContributionsAsync()
    {
        return await dbContext.MembershipContributions.ToListAsync();
    }


    public async Task<IEnumerable<MembershipContribution>> GetMemberContributionsByIdAsync(Guid memberId)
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
        return await dbContext.MembershipContributions.Where(x => x.MemberId.Equals(member.Id)).ToListAsync();
    }

    public async Task<MembershipContribution?> GetMembershipByIdAsync(Guid id)
    {
        return await dbContext.MembershipContributions.FindAsync(id);
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await dbContext.MembershipContributions
            .Where(c => c.Id == contributionId)
            .ExecuteUpdateAsync(c => c.SetProperty(p => p.PaymentStatus, PaymentStatus.Completed));
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }
}
