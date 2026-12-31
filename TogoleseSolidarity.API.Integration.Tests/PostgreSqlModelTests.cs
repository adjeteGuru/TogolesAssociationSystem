using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.API.Integration.Tests;

public class PostgreSqlModelTests
{
    private static PostgreSqlAppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PostgreSqlAppDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .Options;
        return new PostgreSqlAppDbContext(options);
    }

    [Fact]
    public void Model_separates_calendar_dates_from_utc_instants_and_preserves_calendar_clock()
    {
        using var db = CreateContext();
        var member = db.Model.FindEntityType(typeof(Member))!;
        var calendar = member.FindProperty(nameof(Member.MembershipDate))!;
        Assert.Equal("timestamp without time zone", calendar.GetColumnType());
        var campaign = db.Model.FindEntityType(typeof(Campaign))!;
        Assert.Equal("timestamp without time zone", campaign.FindProperty(nameof(Campaign.EventDate))!.GetColumnType());
        Assert.Equal("timestamp with time zone", member.FindProperty(nameof(Member.LockoutEnd))!.GetColumnType());
        var convert = calendar.GetTypeMapping().Converter!;
        var utc = new DateTime(2026, 3, 8, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(DateTime.SpecifyKind(utc, DateTimeKind.Unspecified), convert.ConvertToProvider(utc));
        Assert.Equal(DateTimeKind.Unspecified, ((DateTime)convert.ConvertToProvider(utc)!).Kind);
    }

    [Fact]
    public void Relational_model_script_contains_all_tables_foreign_keys_and_seed()
    {
        using var db = CreateContext();
        var sql = db.Database.GenerateCreateScript();
        foreach (var table in new[] { "Members", "Campaigns", "Claims", "Contributions", "CommunityFeatures", "RefreshTokens", "UnpaidContributionLogs" })
            Assert.Contains($"CREATE TABLE \"{table}\"", sql);
        Assert.Contains("FOREIGN KEY", sql);
        Assert.Contains("INSERT INTO \"CommunityFeatures\"", sql);
        Assert.DoesNotContain("INSERT INTO \"Members\"", sql);
        Assert.Contains("\"MustChangePassword\" boolean", sql);
        Assert.Contains("\"SharesNextOfKinContact\" boolean", sql);
        Assert.Contains("\"EventDate\" timestamp without time zone", sql);
    }

    [Fact]
    public void Calendar_comparison_can_be_translated_without_a_database_connection()
    {
        using var db = CreateContext();
        var date = new DateTime(2026, 3, 8, 0, 0, 0, DateTimeKind.Utc);
        var sql = db.Members.Where(m => m.MembershipDate.HasValue && m.MembershipDate.Value.Date <= date.Date).ToQueryString();
        Assert.Contains("MembershipDate", sql);
    }

    [Fact]
    public void Sql_server_context_still_discovers_existing_migrations()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=localhost;Database=unused;User Id=unused;Password=unused;TrustServerCertificate=True")
            .Options;
        using var db = new AppDbContext(options);
        var migrations = db.Database.GetMigrations().ToArray();
        Assert.Contains("20260308123330_InitialCreate", migrations);
        Assert.Contains("20261204130000_AdminTemporaryPasswordReset", migrations);
        Assert.Contains("20261230190219_PreserveDeceasedContributionHistory", migrations);
        Assert.Contains("20261230204028_EventCampaigns", migrations);
        Assert.Contains("20261231183950_NextOfKinContactSharing", migrations);
    }
}