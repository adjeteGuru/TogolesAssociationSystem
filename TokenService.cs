Plan(pseudocode - detailed)
1.Add a method signature to ITokenService:
   Task<List<RefreshToken>> GetActiveRefreshTokensForUserAsync(Guid userId);

2.Implement the method in TokenService:
   -Use the injected DbContext (e.g. AppDbContext) that exposes DbSet<RefreshToken> RefreshTokens.
   - Define "active" as:
       -Not revoked(Revoked == false OR RevokedAt == null depending on model)
       - Not expired(ExpiresAt > DateTime.UtcNow)
   - Query the database:
       -Use AsNoTracking() for read - only performance.
       - Filter by UserId == userId and the active conditions.
       - Optionally include related navigation properties if needed(e.g.User).
       - Order results(optional) by ExpiresAt descending or created date.
       - Return List<RefreshToken> via ToListAsync().
   - Handle null/empty gracefully (return empty list).
   - Ensure method is asynchronous and cancellation-token friendly (optional).

3. Callers (e.g., controllers or admin tools) can call this method to inspect active tokens,
   or use it in combination with RevokeAllRefreshTokensForUserAsync to revoke them.

4. Minimal defensive coding:
   -Normalize userId(it's a Guid).
   - Catch exceptions at higher level; keep this method focused on data retrieval.

Implementation:
- Add the method to TokenService class below. This code assumes:
  -AppDbContext exists and has DbSet<RefreshToken> RefreshTokens
  - RefreshToken has properties: Guid UserId, DateTime ExpiresAt, bool Revoked or DateTime? RevokedAt
  - Microsoft.EntityFrameworkCore is available for EF Core extensions

C# TogolesAssociationSystem.API\Services\TokenService.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.API.Services
{
    public class TokenService : ITokenService
    {
        private readonly AppDbContext db;

        public TokenService(AppDbContext db)
        {
            this.db = db;
        }

        // Existing methods omitted for brevity...

        /// <summary>
        /// Retrieves all active (not revoked and not expired) refresh tokens for the specified user.
        /// </summary>
        /// <param name="userId">User (member) id.</param>
        /// <returns>List of active RefreshToken entities (empty list if none).</returns>
        public async Task<List<RefreshToken>> GetActiveRefreshTokensForUserAsync(Guid userId)
        {
            var now = DateTime.UtcNow;

            // Adjust filter depending on your RefreshToken model:
            // - If you have a boolean 'Revoked' use t.Revoked == false
            // - If you use DateTime? 'RevokedAt', check t.RevokedAt == null
            // Here we handle both shapes defensively.

            var query = db.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId && t.ExpiresAt > now);

            // If model has boolean Revoked
            query = query.Where(t =>
                // Cast dynamic checks: prefer boolean property if present, otherwise check RevokedAt
                // Use EF Core property access; attempt both checks but keep expressions simple.
                // Note: If both properties exist, Revoked boolean takes precedence.
                EF.Property<bool?>(t, "Revoked") == false || EF.Property<DateTime?>(t, "RevokedAt") == null
            );

            // Optional: order by expiry descending so soonest-expiring appear last/first as desired
            var tokens = await query.OrderByDescending(t => t.ExpiresAt).ToListAsync();

            return tokens ?? new List<RefreshToken>();
        }

        // Optionally expose a RevokeAllRefreshTokensForUserAsync that calls this method and revokes them.
    }
}
