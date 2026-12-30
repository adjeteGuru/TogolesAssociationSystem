using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TogoleseSolidarity.Infrastructure.Database;

/// <summary>Coordinates all operations that can remove an active administrator.</summary>
public static class AdministratorGuard
{
    public const string LastAdministratorMessage = "The last active administrator cannot be removed or deactivated.";

    public static async Task<IDbContextTransaction?> AcquireAsync(AppDbContext db)
    {
        // The in-memory provider is used only by tests and has no transaction support.
        if (!db.Database.IsRelational()) return null;

        // PostgreSQL READ COMMITTED takes a fresh snapshot after waiting for the
        // advisory lock. SERIALIZABLE can retain a stale snapshot taken while
        // waiting and therefore needs whole-transaction retry handling.
        var transaction = await db.Database.BeginTransactionAsync(
            db.Database.IsNpgsql() ? IsolationLevel.ReadCommitted : IsolationLevel.Serializable);
        try
        {
            if (db.Database.IsSqlServer())
            {
                await db.Database.ExecuteSqlRawAsync(@"DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = 'TogoSolidarity.ActiveAdministrators',
                        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                    IF @result < 0 THROW 51000, 'Could not acquire administrator lock.', 1;");
            }
            else if (db.Database.IsNpgsql())
            {
                await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '15s';");
                await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1953462127, 1633971566);");
                await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = DEFAULT;");
            }
            return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public static async Task EnsureCanDeactivateAsync(AppDbContext db, Guid id)
    {
        bool isActiveAdmin = await db.Members.AsNoTracking()
            .AnyAsync(m => m.Id == id && m.IsActive && m.IsAdmin);
        if (isActiveAdmin && await db.Members.CountAsync(m => m.IsActive && m.IsAdmin) <= 1)
            throw new LastAdministratorException();
    }
}

public sealed class LastAdministratorException : Exception
{
    public LastAdministratorException() : base(AdministratorGuard.LastAdministratorMessage) { }
}