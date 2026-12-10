using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class ClaimRepository(AppDbContext dbContext) : IClaimRepository
{
    public async Task CreateClaimAsync(Claim claim)
    {
        if (claim is null || claim.MemberId == Guid.Empty)
        {
            return;
        }

        await using var transaction = await AdministratorGuard.AcquireAsync(dbContext);
        var member = await dbContext.Members
            .Where(x => x.Id == claim.MemberId)
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .FirstOrDefaultAsync();

        if (IsInvalidClaim(member))
        {
            return;
        }

        if (claim.ClaimType == ClaimType.Death)
        {
            await AdministratorGuard.EnsureCanDeactivateAsync(dbContext, member!.Id);
            HandleDeathClaim(member!);
        }
        else
        {
            if (ClaimExistsCheck(member!, ClaimType.Disability))
            {
                return;
            }
            member!.TotalClaimRemain--;
        }

        await dbContext.Claims.AddAsync(claim);

        await SaveChangesAsync();
        if (transaction != null) await transaction.CommitAsync();
    }

    public async Task<Claim?> GetClaimByIdAsync(Guid id)
    {
        return await dbContext.Claims.FindAsync(id);
    }

    public async Task<IEnumerable<Claim>> GetClaimsAsync()
    {
        return await dbContext.Claims.ToListAsync();
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }

    private bool ClaimExistsCheck(Member member, ClaimType claimType)
    {
        return dbContext.Claims.Any(x => x.MemberId == member.Id && x.ClaimType == claimType);
    }

    private static bool IsInvalidClaim(Member? member)
    {
        return member == null || !member.IsActive || member.TotalClaimRemain <= 0;
    }

    private static void HandleDeathClaim(Member member)
    {
        member.IsActive = false;
        member.IsEligibleToClaim = false;
        member.TotalClaimRemain = 0;
    }
}
