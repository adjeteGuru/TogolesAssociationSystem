using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MemberRepository(AppDbContext dbContext) : IMemberRepository
{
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

    public async Task<IEnumerable<Member>> GetAllExisitingMembersAsync()
    {
        return await dbContext.Members
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .AsSplitQuery()
            .ToListAsync();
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
            var trackedEntity = dbContext.Members.Local.FirstOrDefault(e => e.Id == member.Id);
            if (trackedEntity != null)
            {
                dbContext.Entry(trackedEntity).State = EntityState.Detached;
            }

            dbContext.Members.Update(member);
            await SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            var entry = ex.Entries.SingleOrDefault();
            if (entry != null)
            {
                await entry.ReloadAsync();
            }
            throw;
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
    
    public async Task<Guid?> GetMemberIdByDetailsAsync(string? firstName, string? lastName, string? email = null)
    {
        Member? member = null;

        if (!string.IsNullOrWhiteSpace(email))
        {
            member = await dbContext.Members
                .Where(x => x.Email != null && x.Email.ToLower() == email.ToLower())
                .FirstOrDefaultAsync();
        }

        //if (member == null && !string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(lastName))
        //{
        //    member = await dbContext.Members
        //        .Where(x => x.FirstName != null && x.LastName != null &&
        //                    x.FirstName.ToLower() == firstName.ToLower() &&
        //                    x.LastName.ToLower() == lastName.ToLower())
        //        .FirstOrDefaultAsync();
        //}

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

    public async Task<bool> CheckMemberExists(string email)
    {
       return await dbContext.Members.AnyAsync(x => x.Email == email);
    }

    //    public async Task UpdateContributionStatusAsync(MembershipContribution contribution)
    //    {
    //        if (contribution == null || contribution.Id == Guid.Empty)
    //        {
    //            return;
    //        }

    //        var member = await dbContext.Members
    //            .Include(m => m.Memberships)
    //            .FirstOrDefaultAsync(m => m.Id == contribution.MemberId);

    //        if (member?.Memberships == null)
    //        {
    //            return;
    //        }

    //        var membershipContribution = member.Memberships.FirstOrDefault(mc => mc != null && mc.Id == contribution.Id);
    //        if (membershipContribution == null)
    //        {
    //            return;
    //        }

    //        //membershipContribution.PaymentStatus = contribution.PaymentStatus;
    //        //membershipContribution.Amount = contribution.Amount;

    //       // dbContext.MembershipContributions.Update(membershipContribution);
    //        dbContext.Members.Update(member);
    //        await SaveChangesAsync();
    //    }
}
