using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
    IOptions<JwtOptions> options) : IMemberRepository
{
    private string GetJwtSecret()
    {
        string? secret = options.Value.SigningkeySecret;

        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new InvalidOperationException(
                "JWT signing key 'SigningkeySecret' not found in configuration. " +
                "Ensure it's configured in: " +
                "1. Azure App Service Configuration (recommended), or " +
                "2. Azure Key Vault (if VaultUri is set), or " +
                "3. appsettings.{Environment}.json for development");
        }

        return secret;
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
                string secretValue = GetJwtSecret();

                List<System.Security.Claims.Claim> claims = new List<System.Security.Claims.Claim>
                {
                    new(JwtRegisteredClaimNames.Sub, userId.ToString()),
                    new("email", created.Email ?? string.Empty),
                    new("registration", "true") // signal this token is for registration flow only
                };
                SymmetricSecurityKey securityKey = new SymmetricSecurityKey(Convert.FromBase64String(secretValue));
                SigningCredentials signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

                DateTime expires = DateTime.UtcNow.AddMinutes(15); // short-lived

                // Create JWT with custom issuer/audience (matches Program.cs validation)
                JwtSecurityToken jwt = new JwtSecurityToken(
                    issuer: options.Value.Issuer,
                    audience: options.Value.Audience,
                    claims: claims,
                    notBefore: DateTime.UtcNow,
                    expires: expires,
                    signingCredentials: signingCredentials);

                string registrationToken = new JwtSecurityTokenHandler().WriteToken(jwt);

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
        IQueryable<Member> collection = dbContext.Members
            .Include(x => x.Memberships)
            .Include(x => x.Claims)
            .Where(m => m.IsActive && m.Claims.All(c => c.ClaimType != ClaimType.Death)) as IQueryable<Member>;

        if (!string.IsNullOrWhiteSpace(filter))
        {
            string sanitizedFilter = filter.Trim().Replace("'", "''");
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

    public Task UpdateMember(Member member) => UpdateMemberCore(member, false);

    public async Task<IReadOnlyList<Member>> FindNextOfKinAsync(Guid requesterId, string name, CancellationToken cancellationToken, Guid? selectedId = null)
    {
        var normalizedName = name.ToUpperInvariant();
        var candidates = dbContext.Members.AsNoTracking()
            .Where(m => m.IsActive && m.SharesNextOfKinContact && m.Id != requesterId &&
                m.Telephone != null && m.Telephone.Trim() != "" &&
                m.FirstName != null && m.FirstName.Trim() != "" && m.LastName != null && m.LastName.Trim() != "")
            .Select(m => new { m.Id, FirstName = m.FirstName!.Trim(), LastName = m.LastName!.Trim(), m.Telephone });
        var matches = selectedId is Guid id
            ? candidates.Where(m => m.Id == id && (m.FirstName + " " + m.LastName).ToUpper() == normalizedName)
            : candidates.Where(m => m.FirstName.ToUpper().StartsWith(normalizedName) ||
                m.LastName.ToUpper().StartsWith(normalizedName) ||
                (m.FirstName + " " + m.LastName).ToUpper().StartsWith(normalizedName) ||
                (m.LastName + " " + m.FirstName).ToUpper().StartsWith(normalizedName));

        return await matches
            .OrderBy(m => m.LastName).ThenBy(m => m.FirstName).ThenBy(m => m.Id).Take(10)
            .Select(m => new Member { Id = m.Id, FirstName = m.FirstName, LastName = m.LastName, Telephone = m.Telephone })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> SetNextOfKinSharingAsync(Guid memberId, bool enabled, CancellationToken cancellationToken)
    {
        var member = await dbContext.Members.AsTracking()
            .SingleOrDefaultAsync(m => m.Id == memberId && m.IsActive, cancellationToken);
        if (member is null) return false;
        member.SharesNextOfKinContact = enabled;
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task UpdateMemberWithStatus(Member member) => UpdateMemberCore(member, true);

    private async Task UpdateMemberCore(Member member, bool updateStatus)
    {
        if (!IsValid(member))
        {
            return;
        }

        try
        {
            await using var transaction = await AdministratorGuard.AcquireAsync(dbContext);
            if (updateStatus && !await dbContext.Members.AsNoTracking().AnyAsync(m => m.Id == member.Id && m.IsActive))
                throw new DbUpdateConcurrencyException("The member is no longer active.");
            if (updateStatus && !member.IsActive)
                await AdministratorGuard.EnsureCanDeactivateAsync(dbContext, member.Id);

            Member? trackedEntity = dbContext.Members.Local.FirstOrDefault(e => e.Id == member.Id);
            if (trackedEntity != null)
            {
                dbContext.Entry(trackedEntity).State = EntityState.Detached;
            }

            dbContext.Members.Update(member);
            // A detached or cached entity can contain an obsolete privilege value.
            dbContext.Entry(member).Property(m => m.IsAdmin).IsModified = false;
            dbContext.Entry(member).Property(m => m.SharesNextOfKinContact).IsModified = false;
            if (!updateStatus) dbContext.Entry(member).Property(m => m.IsActive).IsModified = false;
            await SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();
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
        // Account/security updates (password resets, login lockout counters, etc.)
        // must work for every existing member, including members not currently
        // eligible to make a claim.
        return member.Id != Guid.Empty && dbContext.Members.Any(x => x.Id == member.Id);
    }

    public async Task<bool> CheckMemberExists(string email)
    {
        return await dbContext.Members.AnyAsync(x => x.Email == email);
    }

    public async Task<int> CountMembersAsync(String? filter)
    {
        IQueryable<Member> collection = dbContext.Members
            .Where(m => m.IsActive && m.Claims.All(c => c.ClaimType != ClaimType.Death)) as IQueryable<Member>;
        if (!string.IsNullOrWhiteSpace(filter))
        {
            string sanitizedFilter = filter.Trim().Replace("'", "''");
            collection = collection
                .Where(member => member.LastName != null && member.LastName.ToLower()
                .Contains(sanitizedFilter.ToLower()));
        }
        return await collection.CountAsync();
    }

    public async Task<IEnumerable<Member?>> GetAllExistingMembersFreshAsync()
    {
        return await dbContext.Members
            .AsNoTracking() // Don't use EF tracking
            .Include(m => m.Memberships) // Force fresh load
            .Include(m => m.Claims)
            .ToListAsync();
    }
}
