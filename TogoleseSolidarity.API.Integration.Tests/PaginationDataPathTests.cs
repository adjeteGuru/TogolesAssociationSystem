using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.API.Integration.Tests;

[Collection("Administrator environment")]
public class PaginationDataPathTests
{
    [Fact]
    public async Task ControllersAndClients_ExchangeTwoPagesWithPreservedReferencesAndHeaders()
    {
        string[] keys = ["ConnectionStrings__WebConnectionString", "JwtOptions__SigningkeySecret", "JwtOptions__Issuer", "JwtOptions__Audience"];
        var original = keys.ToDictionary(key => key, Environment.GetEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(keys[0], "Server=unused;Database=unused;");
            Environment.SetEnvironmentVariable(keys[1], Convert.ToBase64String(Encoding.UTF8.GetBytes("test-only-signing-key-with-at-least-32-bytes")));
            Environment.SetEnvironmentVariable(keys[2], "integration-tests");
            Environment.SetEnvironmentVariable(keys[3], "integration-tests");

            string databaseName = Guid.NewGuid().ToString();
            using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<DbContextOptions<AppDbContext>>();
                    services.RemoveAll<AppDbContext>();
                    services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "PaginationTest";
                        options.DefaultChallengeScheme = "PaginationTest";
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("PaginationTest", _ => { });
                });
            });
            using var client = factory.CreateClient();
            var campaign1 = Guid.Parse("10000000-0000-0000-0000-000000000001");
            var campaign2 = Guid.Parse("20000000-0000-0000-0000-000000000002");
            var member1 = Guid.Parse("30000000-0000-0000-0000-000000000003");
            var member2 = Guid.Parse("40000000-0000-0000-0000-000000000004");
            var member3 = Guid.Parse("50000000-0000-0000-0000-000000000005");
            var member4 = Guid.Parse("60000000-0000-0000-0000-000000000006");
            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await db.Database.EnsureCreatedAsync();
                db.Members.RemoveRange(db.Members);
                await db.SaveChangesAsync();
                db.Campaigns.AddRange(
                    new Campaign { Id = campaign1, CampaignName = "Alpha", StartDate = new DateTime(2024, 1, 1), Status = Status.Closed, Amount = 15 },
                    new Campaign { Id = campaign2, CampaignName = "Beta", StartDate = new DateTime(2024, 1, 1), Status = Status.Closed, Amount = 20 });
                db.Members.AddRange(
                    NewMember(member1, "A"), NewMember(member2, "B"), NewMember(member3, "C"), NewMember(member4, "D"));
                db.Contributions.AddRange(
                    NewContribution(member1, campaign1, 100, new DateTime(2024, 2, 1)),
                    NewContribution(member1, campaign2, 300, new DateTime(2024, 3, 1)),
                    NewContribution(member2, campaign1, 200, new DateTime(2024, 2, 2)));
                db.UnpaidContributionLogs.AddRange(
                    new UnpaidContributionLog { Id = Guid.NewGuid(), MemberId = member3, CampaignId = campaign1 },
                    new UnpaidContributionLog { Id = Guid.NewGuid(), MemberId = member3, CampaignId = campaign2 });
                await db.SaveChangesAsync();
            }

            using var raw = await client.GetAsync($"/api/v1/members/campaigns/{campaign1}/paid-unpaid-members?paidPageNumber=1&paidPageSize=1&unpaidPageNumber=2&unpaidPageSize=1");
            raw.EnsureSuccessStatusCode();
            string json = await raw.Content.ReadAsStringAsync();
            Assert.Contains("\"$id\"", json);
            Assert.Contains("\"$values\"", json);
            Assert.Equal("2", Assert.Single(raw.Headers.GetValues("X-Paid-Total-Count")));
            Assert.Equal("2", Assert.Single(raw.Headers.GetValues("X-Unpaid-Page-Number")));

            var tokens = new EmptyTokenStore();
            var alerts = new RecordingAlerts();
            var memberService = new MemberService(client, alerts, NullLogger<MemberService>.Instance, tokens,
                new CustomAuthStateProvider(tokens, NullLogger<CustomAuthStateProvider>.Instance), new EmptyRegistrationTokenStore());
            var campaignService = new CampaignService(client, NullLogger<CampaignService>.Instance, tokens, alerts);

            var first = await memberService.GetCampaignMembersAsync(campaign1, 1, 1, 2, 1);
            var second = await memberService.GetCampaignMembersAsync(campaign1, 2, 1, 1, 1, true);
            Assert.Equal(member1, Assert.Single(first.PaidMembers).Id);
            Assert.Equal(member4, Assert.Single(first.UnpaidMembers).Id);
            Assert.Equal(member2, Assert.Single(second.PaidMembers).Id);
            Assert.Equal(member3, Assert.Single(second.UnpaidMembers).Id);
            Assert.Equal((2, 1, 1, 2), (first.PaidTotalCount, first.PaidCurrentPage, first.PaidPageSize, first.PaidTotalPages));
            Assert.Equal((2, 2, 1, 2), (first.UnpaidTotalCount, first.UnpaidCurrentPage, first.UnpaidPageSize, first.UnpaidTotalPages));
            Assert.Equal(300m, first.TotalAmount);

            var memberPage1 = await memberService.GetMemberByIdAsync(member1, 1, 1);
            var memberPage2 = await memberService.GetMemberByIdAsync(member1, 2, 1);
            Assert.NotNull(memberPage1);
            Assert.NotNull(memberPage2);
            Assert.Equal(300, Assert.Single(memberPage1.Memberships)!.Amount);
            Assert.Equal(100, Assert.Single(memberPage2.Memberships)!.Amount);
            Assert.Equal((2, 2, 1, 2), (memberPage2.TotalContributionsCount, memberPage2.CurrentPage, memberPage2.PageSize, memberPage2.TotalPages));

            var history1 = Assert.Single(await campaignService.GetUnpaidMembersGroupedByCampaignAsync(null, false, 1, 1));
            var history2 = Assert.Single(await campaignService.GetUnpaidMembersGroupedByCampaignAsync(null, false, 2, 1));
            Assert.Equal(campaign1, history1.CampaignId);
            Assert.Equal(campaign2, history2.CampaignId);
            Assert.Contains(history1.Members, member => member.Id == member3);
            Assert.Equal((2, 1, 1, 2), (history1.TotalCampaigns, history1.CurrentPage, history1.PageSize, history1.TotalPages));
            Assert.Equal((2, 2, 1, 2), (history2.TotalCampaigns, history2.CurrentPage, history2.PageSize, history2.TotalPages));

            var normalizedMember = await memberService.GetMemberByIdAsync(member1, 0, 101);
            var normalizedCampaign = await memberService.GetCampaignMembersAsync(campaign1, 0, 101, 0, 101);
            var normalizedHistory = await campaignService.GetUnpaidMembersGroupedByCampaignAsync(null, false, 0, 101);
            Assert.NotNull(normalizedMember);
            Assert.Equal((1, 100), (normalizedMember.CurrentPage, normalizedMember.PageSize));
            Assert.Equal((1, 100, 1, 100), (normalizedCampaign.PaidCurrentPage, normalizedCampaign.PaidPageSize, normalizedCampaign.UnpaidCurrentPage, normalizedCampaign.UnpaidPageSize));
            Assert.All(normalizedHistory, item => Assert.Equal((1, 100), (item.CurrentPage, item.PageSize)));
            Assert.Equal(2, normalizedHistory.Count());

            // Headers exist on an out-of-range page, but the client contract stores them only on returned items.
            using var emptyPage = await client.GetAsync("/api/v1/campaigns/unpaid-grouped?pageNumber=3&pageSize=1");
            emptyPage.EnsureSuccessStatusCode();
            Assert.Equal("2", Assert.Single(emptyPage.Headers.GetValues("X-Total-Count")));
            Assert.Equal("2", Assert.Single(emptyPage.Headers.GetValues("X-Total-Pages")));
            Assert.Empty(await campaignService.GetUnpaidMembersGroupedByCampaignAsync(null, false, 3, 1));
            Assert.Empty(alerts.Messages);
        }
        finally
        {
            foreach (var pair in original) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
        }
    }

    private static Member NewMember(Guid id, string lastName) => new()
    {
        Id = id, FirstName = "Test", LastName = lastName, MembershipDate = new DateTime(2023, 1, 1), IsActive = true
    };

    private static Contribution NewContribution(Guid memberId, Guid campaignId, long amount, DateTime date) => new()
    {
        Id = Guid.NewGuid(), MemberId = memberId, CampaignId = campaignId, Amount = amount,
        DateOfContribution = date, PaymentStatus = PaymentStatus.Paid
    };

    private sealed class EmptyTokenStore : ITokenStore
    {
        public string? AccessToken => null;
        public string? RefreshToken => null;
        public Task SetAsync(string accessToken, string? refreshToken = null) => Task.CompletedTask;
        public Task<string?> GetRefreshTokenAsync() => Task.FromResult<string?>(null);
        public Task ClearAsync() => Task.CompletedTask;
        public void ClearAccessToken() { }
    }

    private sealed class EmptyRegistrationTokenStore : IRegistrationTokenStore
    {
        public string? RegistrationToken => null;
        public void SetRegistration(string token) { }
        public void ClearRegistration() { }
    }

    private sealed class RecordingAlerts : IAlertService
    {
        public event Action<string?>? OnAlert;
        public List<string> Messages { get; } = [];
        public void ShowAlert(string message) { Messages.Add(message); OnAlert?.Invoke(message); }
    }
}