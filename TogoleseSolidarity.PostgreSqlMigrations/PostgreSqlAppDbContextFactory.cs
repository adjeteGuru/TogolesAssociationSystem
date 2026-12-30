using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.PostgreSqlMigrations;

public sealed class PostgreSqlAppDbContextFactory : IDesignTimeDbContextFactory<PostgreSqlAppDbContext>
{
    public PostgreSqlAppDbContext CreateDbContext(string[] args)
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("Database__Provider"), "PostgreSQL", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Set Database__Provider=PostgreSQL explicitly for PostgreSQL migration commands.");

        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__PostgreSqlConnectionString");
        if (string.IsNullOrWhiteSpace(connection))
            throw new InvalidOperationException("Set ConnectionStrings__PostgreSqlConnectionString to the NEW EMPTY trial database.");

        var options = new DbContextOptionsBuilder<PostgreSqlAppDbContext>()
            .UseNpgsql(connection, pg => pg.MigrationsAssembly(PostgreSqlAppDbContext.MigrationsAssembly)
                .MigrationsHistoryTable(PostgreSqlAppDbContext.HistoryTable))
            .Options;
        return new PostgreSqlAppDbContext(options);
    }
}