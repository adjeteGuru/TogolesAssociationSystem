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

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await dbContext.Contributions
            .Where(c => c.Id == contributionId)
            .ExecuteUpdateAsync(c => c.SetProperty(p => p.PaymentStatus, PaymentStatus.Paid));
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }
}
