using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MemberRepository(AppDbContext dbContext) : IMemberRepository
{
    public async Task CreateClaimAsync(Claim claim)
    {
        if (claim is null)
        {
            return;
        }
        var member = await GetMemberByIdAsync(claim.MemberId);

        if (IsInvalidClaim(member))
        {
            return;
        }

        if (claim.ClaimType == ClaimType.Death)
        {
            HandleDeathClaim(member!);
        }
        else
        {
            if (ClaimExists(member!, ClaimType.Disability))
            {
                return;
            }
            member!.TotalClaimRemain -= 1;
        }

        dbContext.Claims.Add(claim);
        dbContext.Members.Update(member!);

        await SaveChangesAsync();
    }

    public async Task CreateMember(Member member)
    {
        if (member is null)
        {
            return;
        }

        try
        {
            await dbContext.Members.AddAsync(member);

            await SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.Entry(member).State = EntityState.Detached;
            throw;
        }
        catch (DbUpdateException)
        {
            throw;
        }
    }

    public async Task CreateMembership(MembershipContribution membership)
    {
        if (membership is null)
        {
            return;
        }
        await dbContext.MembershipContributions.AddAsync(membership);

        await SaveChangesAsync();
    }

    public async Task<IEnumerable<Member>> GetAllExisitingMembersAsync()
    {
        return await dbContext.Members
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .ToListAsync();
    }

    public async Task<Claim?> GetClaimByIdAsync(Guid id)
    {
        return await dbContext.Claims.FindAsync(id);
    }

    public async Task<IEnumerable<Claim>> GetClaimsAsync()
    {
        return await dbContext.Claims.ToListAsync();
    }

    public async Task<IEnumerable<Claim>> GetClaimsByMemberIdAsync(Guid memberId)
    {
        var member = await GetMemberByIdAsync(memberId);
        if (member is null)
        {
            return [];
        }
        return await dbContext.Claims.Where(x => x.MemberId.Equals(member.Id)).ToListAsync();
    }

    public async Task<IEnumerable<MembershipContribution>> GetContributionsAsync()
    {
        return await dbContext.MembershipContributions.ToListAsync();
    }

    public async Task<Member?> GetMemberByIdAsync(Guid id)
    {
        if (id == Guid.Empty) return null;

        return await dbContext.Members
            .Where(x => x.Id == id && x.IsActive)
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .FirstOrDefaultAsync();
    }

    public async Task<IEnumerable<MembershipContribution>> GetMemberContributionsByIdAsync(Guid memberId)
    {
        var member = await GetMemberByIdAsync(memberId);
        if (member is null)
        {
            return [];
        }
        return await dbContext.MembershipContributions.Where(x => x.MemberId.Equals(member.Id)).ToListAsync();
    }

    public async Task<IEnumerable<Member>> GetMembersAsync(string? filter, int pageNumber, int pageSize)
    {
        var collection = dbContext.Members
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .Where(m => m.IsActive && m.Claims.All(c => c.ClaimType != ClaimType.Death)) as IQueryable<Member>;

        if (!string.IsNullOrWhiteSpace(filter))
        {
            var sanitizedFilter = filter.Trim().Replace("'", "''");
            collection = collection
                .Where(member => member.LastName != null && member.LastName.ToLower()
                .Contains(sanitizedFilter.ToLower()));
        }

        return await collection
            .OrderBy(member => member.LastName)
            .Skip(pageSize * (pageNumber - 1))
            .Take(pageSize)
            .AsSplitQuery()
            .ToListAsync();
    }



    public async Task<MembershipContribution?> GetMembershipByIdAsync(Guid id)
    {
        return await dbContext.MembershipContributions.FindAsync(id);
    }

    public async Task<Member?> RetrieveMember(string firstname, string lastname)
    {
        return await dbContext.Members
        .Where(x => x.FirstName != null && x.LastName != null &&
                    x.FirstName.ToLower() == firstname.ToLower() &&
                    x.LastName.ToLower() == lastname.ToLower())
        .Include(x => x.Memberships)
        .Include(x => x.Claims)
        .AsSplitQuery()
        .FirstOrDefaultAsync();
    }

    public async Task<bool> SaveChangesAsync()
    {
        return await dbContext.SaveChangesAsync() >= 0;
    }

    public async Task UpdateMember(Member member)
    {
        if (!IsValid(member))
        {
            return;
        }

        try
        {
            dbContext.Members.Update(member);

            await SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Optionally, log the exception or handle as needed
            var entry = ex.Entries.SingleOrDefault();
            if (entry != null)
            {
                // Refresh the original values to reflect current database values
                await entry.ReloadAsync();
            }
            throw; // Rethrow or handle as appropriate for your application
        }
    }

    public async Task<Member> GetMemberByEmail(string email)
    {
        return await dbContext.Members
            .Where(x => x.Email != null && x.Email.ToLower() == email.ToLower())
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .FirstOrDefaultAsync() ?? new Member();
    }
    
    public async Task<Guid?> GetMemberIdByDetailsAsync(string? firstName = null, string? lastName = null, string? email = null)
    {
        if (string.IsNullOrWhiteSpace(email) || (string.IsNullOrWhiteSpace(firstName) && string.IsNullOrWhiteSpace(lastName)))
        {
            return null;
        }

        Member? member = null;

        if (!string.IsNullOrWhiteSpace(email))
        {
            member = await dbContext.Members
                .Where(x => x.Email != null && x.Email.ToLower() == email.ToLower())
                .FirstOrDefaultAsync();
        }

        if (member == null && !string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(lastName))
        {
            member = await dbContext.Members
                .Where(x => x.FirstName != null && x.LastName != null &&
                            x.FirstName.ToLower() == firstName.ToLower() &&
                            x.LastName.ToLower() == lastName.ToLower())
                .FirstOrDefaultAsync();
        }

        if (member != null && string.IsNullOrWhiteSpace(member.Email) && !string.IsNullOrWhiteSpace(email))
        {
            member.Email = email;
            await UpdateMember(member);
        }

        return member?.Id != Guid.Empty ? member?.Id : null;
    }

    private bool IsValid(Member member)
    {
        return dbContext.Members.Any(x => x.Id == member.Id && x.IsEligibleToClaim);
    }

    private static void HandleDeathClaim(Member member)
    {
        member.IsActive = false;
        member.IsEligibleToClaim = false;
        member.TotalClaimRemain = 0;
    }

    private bool ClaimExists(Member member, ClaimType claimType)
    {
        return dbContext.Claims.Any(x => x.MemberId == member.Id && x.ClaimType == claimType);
    }

    private static bool IsInvalidClaim(Member? member)
    {
        return member == null || !member.IsActive || member.TotalClaimRemain <= 0;
    }

    public async Task MarkContributionAsPaidAsync(Guid contributionId)
    {
        await dbContext.MembershipContributions
            .Where(c => c.Id == contributionId)
            .ExecuteUpdateAsync(c => c.SetProperty(p => p.PaymentStatus, PaymentStatus.Completed));
    }
}
