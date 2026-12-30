using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TogoleseSolidarity.Domain.Entities;

namespace TogoleseSolidarity.Infrastructure.Database;

// A distinct context prevents EF from discovering the SQL Server migrations.
public sealed class PostgreSqlAppDbContext(DbContextOptions<PostgreSqlAppDbContext> options)
    : AppDbContext(options)
{
    public const string MigrationsAssembly = "TogoleseSolidarity.PostgreSqlMigrations";
    public const string HistoryTable = "__EFPostgreSqlMigrationsHistory";

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Calendar values are stored without a timezone; preserve their clock/date
        // rather than shifting them by the machine's local offset. Security/token
        // timestamps remain Npgsql's UTC-only timestamp with time zone mapping.
        var calendar = new ValueConverter<DateTime, DateTime>(
            value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
            value => DateTime.SpecifyKind(value, DateTimeKind.Unspecified));

        builder.Entity<Member>().Property(x => x.MembershipDate).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
        builder.Entity<Campaign>().Property(x => x.StartDate).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
        builder.Entity<Campaign>().Property(x => x.EndDate).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
        builder.Entity<Campaign>().Property(x => x.EventDate).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
        builder.Entity<Claim>().Property(x => x.ClaimDate).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
        builder.Entity<Contribution>().Property(x => x.DateOfContribution).HasConversion(calendar)
            .HasColumnType("timestamp without time zone");
    }
}