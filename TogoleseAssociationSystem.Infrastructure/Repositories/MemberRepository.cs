using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.Infrastructure.Repositories;

public class MemberRepository(
    AppDbContext dbContext, 
    IConfiguration configuration,
    IOptions<AzureAdSettings> authOptions) : IMemberRepository
{
    private string GetJwtSecret()
    {
        // Get secret from configuration (automatically loaded from Key Vault in production, appsettings in dev)
        // The Key Vault secret name is "signingkey-secret"
        return configuration["signingkey-secret"]
            ?? throw new InvalidOperationException("JWT secret 'signingkey-secret' not found in configuration. Ensure Key Vault is configured properly or secret exists in appsettings for development.");
    }

    public async Task<(string, DateTime)> CreateMember(Member member)
    {
        if (member is null)
        {
            return default;
        }

        try
        {
            await dbContext.Members.AddAsync(member);

            await SaveChangesAsync();

            Member created = await GetMemberByEmail(member.Email);
            if (created != null)
            {
                Guid userId = created.Id;
                var secretValue = GetJwtSecret();
                
                var claims = new List<System.Security.Claims.Claim>
                {
                    new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                    new("email", created.Email ?? string.Empty),
                    new("registration", "true") // signal this token is for registration flow only
                };
                var securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
                var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                DateTime expires = DateTime.UtcNow.AddMinutes(15); // short-lived

                var jwt = new JwtSecurityToken(
                    issuer: authOptions.Value.Issuer,
                    audience: authOptions.Value.Audience,
                    claims: claims,
                    notBefore: DateTime.UtcNow,
                    expires: expires,
                    signingCredentials: signingCredentials);

                var registrationToken = new JwtSecurityTokenHandler().WriteToken(jwt);

                return (registrationToken, expires);
            }

            return default;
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
            Member? trackedEntity = dbContext.Members.Local.FirstOrDefault(e => e.Id == member.Id);
            if (trackedEntity != null)
            {
                dbContext.Entry(trackedEntity).State = EntityState.Detached;
            }

            dbContext.Members.Update(member);
            await SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            EntityEntry? entry = ex.Entries.SingleOrDefault();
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

    public async Task<int> CountMembersAsync(String? filter)
    {
        var collection = dbContext.Members
            .Where(m => m.IsActive && m.Claims.All(c => c.ClaimType != ClaimType.Death)) as IQueryable<Member>;
        if (!string.IsNullOrWhiteSpace(filter))
        {
            var sanitizedFilter = filter.Trim().Replace("'", "''");
            collection = collection
                .Where(member => member.LastName != null && member.LastName.ToLower()
                .Contains(sanitizedFilter.ToLower()));
        }
        return await collection.CountAsync();
    }
}
