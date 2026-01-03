using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;
using Xunit;

namespace TogoleseSolidarity.IntegrationTests.Pages;

public class CleanupUnpaidMemberships_E2ETests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CleanupUnpaidMemberships_E2ETests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    [Fact]
    public async Task CleanupUnpaidMemberships_EndToEnd_RemovesUnpaidContributions()
    {
        // Arrange - Create test data in database
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var member = new Member
        {
            Id = Guid.NewGuid(),
            FirstName = "Test",
            LastName = "User",
            Email = "test@example.com",
            IsActive = true
        };

        var unpaidContribution = new Contribution
        {
            Id = Guid.NewGuid(),
            MemberId = member.Id,
            PaymentStatus = PaymentStatus.Unpaid,
            Amount = 25,
            CampaignId = Guid.NewGuid()
        };

        dbContext.Members.Add(member);
        dbContext.Contributions.Add(unpaidContribution);
        await dbContext.SaveChangesAsync();

        // Act - Call the cleanup endpoint
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "test-token");

        var response = await _client.PostAsync(
            $"/api/v1/members/{member.Id}/cleanup-unpaid-memberships",
            null);

        // Assert
        response.Should().BeSuccessful();
        
        var content = await response.Content.ReadAsStringAsync();
        content.Should().Contain("\"removedCount\":1");

        // Verify database state
        var remainingContributions = await dbContext.Contributions
            .Where(c => c.MemberId == member.Id)
            .ToListAsync();

        remainingContributions.Should().BeEmpty();
    }
}