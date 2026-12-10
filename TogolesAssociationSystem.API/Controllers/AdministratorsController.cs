using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.API.Controllers;

/// <summary>Administration of member administrator privileges.</summary>
[ApiController]
[ApiVersion(1)]
[Route("api/v{version:apiVersion}/administrators")]
[Authorize(Policy = "AdminPrivilege")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AdministratorsController(AppDbContext db, ILogger<AdministratorsController> logger) : ControllerBase
{
    /// <summary>Lists all current active administrators.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AdministratorMemberResponse>>> GetAdministrators()
    {
        return Ok(await db.Members.AsNoTracking().Where(m => m.IsActive && m.IsAdmin)
            .OrderBy(m => m.LastName).ThenBy(m => m.FirstName).ThenBy(m => m.Id)
            .Select(m => new AdministratorMemberResponse(m.Id, m.FirstName, m.LastName, m.Email, m.IsAdmin))
            .ToListAsync());
    }

    /// <summary>Searches active members by name or email.</summary>
    [HttpGet("members")]
    public async Task<ActionResult<AdministratorSearchResponse>> SearchMembers([FromQuery] string? search, [FromQuery] int page = 1)
    {
        const int pageSize = 20;
        page = Math.Clamp(page, 1, 100000);
        var query = db.Members.AsNoTracking().Where(m => m.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(m => (m.FirstName != null && m.FirstName.ToLower().Contains(term)) ||
                (m.LastName != null && m.LastName.ToLower().Contains(term)) ||
                (m.Email != null && m.Email.ToLower().Contains(term)));
        }
        var count = await query.CountAsync();
        var members = await query.OrderBy(m => m.LastName).ThenBy(m => m.FirstName).ThenBy(m => m.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(m => new AdministratorMemberResponse(m.Id, m.FirstName, m.LastName, m.Email, m.IsAdmin))
            .ToListAsync();
        return Ok(new AdministratorSearchResponse(members, count, page, pageSize));
    }

    /// <summary>Grants or revokes administrator privileges for an active member.</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> SetAdministrator(Guid id, [FromBody] SetAdministratorRequest request)
    {
        var subject = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(subject, out var actorId)) return Forbid();

        await using var transaction = await AdministratorGuard.AcquireAsync(db);
        // Check again under the same lock as the change: a revoked admin cannot race a grant.
        if (!await db.Members.AsNoTracking().AnyAsync(m => m.Id == actorId && m.IsActive && m.IsAdmin))
            return Forbid();

        var member = await db.Members.SingleOrDefaultAsync(m => m.Id == id && m.IsActive);
        if (member == null) return NotFound();
        if (member.IsAdmin && request.IsAdmin == false)
        {
            try { await AdministratorGuard.EnsureCanDeactivateAsync(db, id); }
            catch (LastAdministratorException ex) { return Conflict(ex.Message); }
        }

        bool previousPrivilege = member.IsAdmin;
        member.IsAdmin = request.IsAdmin!.Value;
        await db.SaveChangesAsync();
        if (transaction != null) await transaction.CommitAsync();
        if (previousPrivilege != member.IsAdmin)
        {
            logger.LogWarning("Administrator {ActorId} changed administrator access for member {MemberId} to {IsAdmin}.", actorId, id, member.IsAdmin);
        }
        return NoContent();
    }
}

/// <summary>Member details needed to manage administrator privileges.</summary>
public sealed record AdministratorMemberResponse(Guid Id, string? FirstName, string? LastName, string? Email, bool IsAdmin);

/// <summary>A page of active members.</summary>
public sealed record AdministratorSearchResponse(List<AdministratorMemberResponse> Members, int TotalCount, int Page, int PageSize);

/// <summary>The desired administrator privilege state.</summary>
public sealed record SetAdministratorRequest([Required] bool? IsAdmin);