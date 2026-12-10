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

        var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            if (db.Database.IsSqlServer())
            {
                await db.Database.ExecuteSqlRawAsync(@"DECLARE @result int;
                    EXEC @result = sp_getapplock @Resource = 'TogoSolidarity.ActiveAdministrators',
                        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
                    IF @result < 0 THROW 51000, 'Could not acquire administrator lock.', 1;");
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