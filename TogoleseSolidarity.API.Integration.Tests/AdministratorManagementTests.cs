using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Application.Mapping;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;
using TogoleseSolidarity.Infrastructure.Repositories;

namespace TogoleseSolidarity.API.Integration.Tests;

[CollectionDefinition("Administrator environment", DisableParallelization = true)]
public class AdministratorEnvironmentCollection;

[Collection("Administrator environment")]
public class AdministratorManagementTests : IDisposable
{
    private const string Issuer = "integration-tests";
    private static readonly byte[] Key = Encoding.UTF8.GetBytes("test-only-signing-key-with-at-least-32-bytes");
    private static readonly Guid AdminId = Guid.Parse("2b9ba811-10b2-4373-a455-9495548d7a01");
    private static readonly Guid MemberId = Guid.Parse("2b9ba811-10b2-4373-a455-9495548d7a02");
    private readonly Dictionary<string, string?> originalEnvironment = new[]
    {
        "ConnectionStrings__WebConnectionString", "JwtOptions__SigningkeySecret", "JwtOptions__Issuer", "JwtOptions__Audience",
        "Cors__AllowedOrigins__0"
    }.ToDictionary(key => key, Environment.GetEnvironmentVariable);

    public void Dispose()
    {
        foreach (var item in originalEnvironment) Environment.SetEnvironmentVariable(item.Key, item.Value);
    }

    private static WebApplicationFactory<Program> CreateFactory(string? sqlConnectionString = null, string? corsOrigin = null)
    {
        // The API reads these values before deferred test-host configuration is applied.
        Environment.SetEnvironmentVariable("ConnectionStrings__WebConnectionString", "Server=unused;Database=unused;");
        Environment.SetEnvironmentVariable("JwtOptions__SigningkeySecret", Convert.ToBase64String(Key));
        Environment.SetEnvironmentVariable("JwtOptions__Issuer", Issuer);
        Environment.SetEnvironmentVariable("JwtOptions__Audience", Issuer);
        Environment.SetEnvironmentVariable("Cors__AllowedOrigins__0", corsOrigin);
        string database = Guid.NewGuid().ToString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                var values = new Dictionary<string, string?>
                {
                    ["JwtOptions:SigningkeySecret"] = Convert.ToBase64String(Key),
                    ["JwtOptions:Issuer"] = Issuer,
                    ["JwtOptions:Audience"] = Issuer,
                    ["ConnectionStrings:WebConnectionString"] = "Server=unused;Database=unused;"
                };
                config.AddInMemoryCollection(values);
            });
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options =>
                {
                    if (sqlConnectionString is null) options.UseInMemoryDatabase(database);
                    else options.UseSqlServer(sqlConnectionString);
                });
            });
        });
    }

    private static async Task Seed(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        db.Members.RemoveRange(db.Members);
        db.Members.AddRange(
            new Member { Id = AdminId, FirstName = "Alice", LastName = "Admin", Email = "admin@example.test", IsAdmin = true },
            new Member { Id = MemberId, FirstName = "Bob", LastName = "Member", Email = "bob@example.test" });
        await db.SaveChangesAsync();
    }

    private static void Authenticate(HttpClient client, Guid id, bool admin, string? email = null)
    {
        var jwt = new JwtSecurityToken(Issuer, Issuer,
            [new System.Security.Claims.Claim(JwtRegisteredClaimNames.Sub, id.ToString()), new System.Security.Claims.Claim("isAdmin", admin.ToString()), new System.Security.Claims.Claim(JwtRegisteredClaimNames.Email, email ?? "")],
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: new SigningCredentials(new SymmetricSecurityKey(Key), SecurityAlgorithms.HmacSha256));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", new JwtSecurityTokenHandler().WriteToken(jwt));
    }

    [Fact]
    public async Task NextOfKinSharing_RequiresSignInAndStopsLookupAfterOptOut()
    {
        using var factory = CreateFactory();
        using var owner = factory.CreateClient();
        using var requester = factory.CreateClient();
        await Seed(factory);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Members.SingleAsync(m => m.Id == MemberId)).Telephone = "07000000008";
            await db.SaveChangesAsync();
        }

        const string search = "/api/v1/members/next-of-kin?name=bob";
        const string sharing = "/api/v1/members/next-of-kin/sharing";
        Assert.Equal(HttpStatusCode.Unauthorized, (await requester.GetAsync(search)).StatusCode);
        Authenticate(requester, AdminId, true);
        Authenticate(owner, MemberId, false);
        Assert.Empty((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(search))!);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(sharing, new { enabled = true })).StatusCode);
        Assert.Empty((await owner.GetFromJsonAsync<NextOfKinContactResponse[]>(search))!);
        var result = Assert.Single((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(search))!);
        Assert.Equal(new NextOfKinContactResponse(MemberId, "Bob Member", "07000000008"), result);
        Assert.Equal(result, Assert.Single((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(
            "/api/v1/members/next-of-kin?name=memb"))!));
        Assert.Equal(result, Assert.Single((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(
            "/api/v1/members/next-of-kin?name=bob%20member"))!));
        Assert.Equal(result, Assert.Single((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(
            "/api/v1/members/next-of-kin?name=member%20bo"))!));
        Assert.Equal(HttpStatusCode.BadRequest, (await requester.GetAsync("/api/v1/members/next-of-kin?name=bo")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsJsonAsync(sharing, new { enabled = false })).StatusCode);
        Assert.Empty((await requester.GetFromJsonAsync<NextOfKinContactResponse[]>(search))!);
    }

    [Theory]
    [InlineData("https://togosolidaritystatic.z29.web.core.windows.net", true)]
    [InlineData("https://untrusted.example", false)]
    public async Task ProductionCors_OnlyAllowsConfiguredWebsite(string origin, bool allowed)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/authentication/register");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var response = await client.SendAsync(request);
        bool hasAllowedOrigin = response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values);
        Assert.Equal(allowed, hasAllowedOrigin);
        if (allowed) Assert.Contains(origin, values!);
    }

    [Theory]
    [InlineData("https://ghana.example.test", true)]
    [InlineData("https://togosolidaritystatic.z29.web.core.windows.net", false)]
    public async Task CustomCors_ReplacesDefaultWebsite(string origin, bool allowed)
    {
        using var factory = CreateFactory(corsOrigin: "https://ghana.example.test");
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/authentication/register");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        using var response = await client.SendAsync(request);
        bool hasAllowedOrigin = response.Headers.TryGetValues("Access-Control-Allow-Origin", out var values);
        Assert.Equal(allowed, hasAllowedOrigin);
        if (allowed) Assert.Contains(origin, values!);
    }

    [Fact]
    public async Task NewRegistration_CanSignInAndRetrieveOwnProfile()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        const string email = "newmember@example.test";
        const string password = "StrongPassword123!";
        using var registration = await client.PostAsJsonAsync("/api/authentication/register", new
        {
            Email = email,
            FirstName = "New",
            LastName = "Member",
            Telephone = "07123456789",
            Password = password,
            PasswordConfirm = password
        });
        Assert.Equal(HttpStatusCode.OK, registration.StatusCode);

        using var login = await client.PostAsJsonAsync("/api/authentication/login", new { Email = email, Password = password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var loginJson = System.Text.Json.JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        string accessToken = loginJson.RootElement.GetProperty("accessToken").GetString()!;
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        string memberId = jwt.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var profile = await client.GetAsync($"/api/v1/members/{memberId}?excludeZeroAmounts=true&includeTotals=true&pageNumber=1&pageSize=20");
        Assert.Equal(HttpStatusCode.OK, profile.StatusCode);
        var member = Newtonsoft.Json.JsonConvert.DeserializeObject<TogoleseSolidarity.Core.DTOs.MemberRead>(await profile.Content.ReadAsStringAsync());
        Assert.NotNull(member);
        Assert.Equal(email, member.Email);
        Assert.Equal(DateTime.UtcNow.Date, member.MembershipDate?.Date);
    }

    [Fact]
    public async Task Login_AcceptsValidLegacyIdentityPasswordHash()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        const string password = "LegacyPassword123!";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            var hasher = new PasswordHasher<Member>(Options.Create(new PasswordHasherOptions
            {
                CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
            }));
            member.PasswordHash = hasher.HashPassword(member, password);
            await db.SaveChangesAsync();
        }

        using var response = await client.PostAsJsonAsync("/api/authentication/login", new { Email = "bob@example.test", Password = password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProfileCompletion_PreservesServerJoinDate(bool isAdmin)
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Guid id = isAdmin ? AdminId : MemberId;
        string email = isAdmin ? "admin@example.test" : "bob@example.test";
        var joined = new DateTime(2026, 12, 5);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == id);
            member.MembershipDate = joined;
            await db.SaveChangesAsync();
        }

        Authenticate(client, id, isAdmin, email);
        var response = await client.PostAsJsonAsync("/api/v1/members/create-member", new
        {
            Email = email,
            FirstName = "Updated",
            LastName = "Member",
            Title = "Mr",
            MembershipDate = new DateTime(2000, 1, 1),
            NextOfKin = "Family",
            NextOfKinContact = "123456789",
            Relationship = "Family"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var verification = factory.Services.CreateScope();
        var stored = await verification.ServiceProvider.GetRequiredService<AppDbContext>().Members.SingleAsync(m => m.Id == id);
        Assert.Equal(joined, stored.MembershipDate);
        Assert.Equal("Updated", stored.FirstName);
    }

    [Fact]
    public async Task EventCampaigns_AreOptionalAndTrackMembersJoiningBeforeCelebration()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Guid lateId = Guid.NewGuid();
        Guid afterId = Guid.NewGuid();
        DateTime celebration = DateTime.UtcNow.Date.AddDays(10);
        var request = new
        {
            CampaignName = "Independence celebration",
            Description = "Community event",
            ClaimType = ClaimType.Event,
            Amount = 15.50m,
            StartDate = DateTime.UtcNow.Date.AddDays(-5),
            EventDate = celebration
        };
        Authenticate(client, MemberId, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync("/api/v1/campaigns/event-settings", new { Enabled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request)).StatusCode);
        Authenticate(client, AdminId, true);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync("/api/v1/campaigns/event-settings", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/campaigns/event-settings", new { Enabled = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", new
        {
            request.CampaignName, request.Description, request.ClaimType, Amount = 15.001m,
            request.StartDate, request.EventDate
        })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", new
        {
            request.CampaignName, request.Description, request.ClaimType, request.Amount,
            request.StartDate, request.EventDate, FullName = "Bob Member"
        })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/v1/claims/create-claim", new
        {
            MemberFirstName = "Bob", MemberLastName = "Member", ClaimType = ClaimType.Event
        })).StatusCode);

        using var created = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var createdJson = System.Text.Json.JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Guid campaignId = createdJson.RootElement.GetProperty("id").GetGuid();
        using var report = await client.GetAsync("/api/v1/campaigns/opened-campaigns");
        string reportJson = await report.Content.ReadAsStringAsync();
        Assert.Contains("Independence celebration", reportJson);
        Assert.Contains("eventDate", reportJson);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.Claims.AnyAsync(c => c.Id == campaignId));
            (await db.Members.SingleAsync(m => m.Id == MemberId)).MembershipDate = DateTime.UtcNow.Date;
            db.Members.Add(new Member { Id = afterId, FirstName = "After", LastName = "Celebration", Email = "after@example.test", MembershipDate = celebration });
            await db.SaveChangesAsync();
        }
        Authenticate(client, MemberId, false);
        using var available = await client.GetAsync($"/api/v1/campaigns/members/{MemberId}/available-campaigns");
        Assert.Contains(campaignId.ToString(), await available.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        Authenticate(client, AdminId, true);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/v1/campaigns/{campaignId}", new { Id = campaignId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/v1/campaigns/event-settings", new { Enabled = false })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Members.Add(new Member { Id = lateId, FirstName = "Late", LastName = "Joiner", Email = "late@example.test", MembershipDate = DateTime.UtcNow.Date });
            await db.SaveChangesAsync();
        }
        using var unpaid = await client.GetAsync("/api/v1/campaigns/unpaid-grouped");
        string unpaidJson = await unpaid.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, unpaid.StatusCode);
        Assert.Contains("Late", unpaidJson);
        Assert.DoesNotContain("Celebration\"", unpaidJson);
        Assert.Contains(campaignId.ToString(), unpaidJson, StringComparison.OrdinalIgnoreCase);

        Guid paymentId = Guid.NewGuid();
        var payment = new
        {
            ContributionId = paymentId, MemberId = lateId, CampaignId = campaignId,
            PaymentStatus = PaymentStatus.Paid, Amount = 100L, Currency = "GBP"
        };
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PatchAsJsonAsync("/api/v1/members/update-status", payment)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsJsonAsync("/api/v1/members/update-status", new
        {
            payment.ContributionId, payment.MemberId, payment.CampaignId, payment.PaymentStatus, Amount = 1550L, payment.Currency
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PatchAsJsonAsync("/api/v1/members/update-status", new
        {
            ContributionId = Guid.NewGuid(), payment.MemberId, payment.CampaignId, payment.PaymentStatus, Amount = 1550L, payment.Currency
        })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PatchAsJsonAsync("/api/v1/members/update-status", new
        {
            ContributionId = Guid.NewGuid(), MemberId = afterId, payment.CampaignId, payment.PaymentStatus, Amount = 1550L, payment.Currency
        })).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var recorded = await db.Contributions.Where(c => c.CampaignId == campaignId && c.MemberId == lateId).ToListAsync();
            Assert.Single(recorded);
            Assert.Equal(1550, recorded[0].Amount);
        }
        using var afterPayment = await client.GetAsync("/api/v1/campaigns/unpaid-grouped");
        Assert.DoesNotContain("Late", await afterPayment.Content.ReadAsStringAsync());
        using var closed = await client.GetAsync("/api/v1/campaigns/closed-campaigns");
        Assert.Contains(campaignId.ToString(), await closed.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeceasedMemberDeletion_RequiresClosedCampaignAndConfirmation_AndPreservesHistory()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Guid deceasedId = Guid.NewGuid();
        Guid deathCampaignId = Guid.NewGuid();
        Guid anotherDeathCampaignId = Guid.NewGuid();
        Guid previousCampaignId = Guid.NewGuid();
        Guid otherClaimId = Guid.NewGuid();
        Guid livingPaymentId = Guid.NewGuid();
        Guid deceasedPaymentId = Guid.NewGuid();
        Guid anotherPaymentId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Members.SingleAsync(m => m.Id == MemberId)).MembershipDate = DateTime.UtcNow.AddYears(-1);
            db.Members.Add(new Member
            {
                Id = deceasedId, FirstName = "Deceased", LastName = "Person", IsActive = false,
                Email = "deceased@example.test", NextOfKin = "Bob Member", NextOfKinContact = "private-contact"
            });
            db.Claims.AddRange(
                new TogoleseSolidarity.Domain.Entities.Claim { Id = deathCampaignId, MemberId = deceasedId, ClaimType = ClaimType.Death, Name = "Memorial", NextOfKinContact = "private-contact" },
                new TogoleseSolidarity.Domain.Entities.Claim { Id = otherClaimId, MemberId = deceasedId, ClaimType = ClaimType.Disability, Name = "Previous claim" });
            db.Campaigns.AddRange(
                new Campaign { Id = deathCampaignId, CampaignName = "Memorial", ClaimType = ClaimType.Death, Status = Status.Opened, StartDate = DateTime.UtcNow },
                new Campaign { Id = previousCampaignId, CampaignName = "Previous", Status = Status.Closed, StartDate = DateTime.UtcNow },
                new Campaign { Id = otherClaimId, CampaignName = "Previous claim", Status = Status.Closed, StartDate = DateTime.UtcNow });
            db.Contributions.AddRange(
                new Contribution { Id = livingPaymentId, CampaignId = deathCampaignId, MemberId = MemberId, Amount = 1500, PaymentStatus = PaymentStatus.Paid, DateOfContribution = DateTime.UtcNow },
                new Contribution { Id = deceasedPaymentId, CampaignId = previousCampaignId, MemberId = deceasedId, Amount = 700, PaymentStatus = PaymentStatus.Paid, DateOfContribution = DateTime.UtcNow },
                new Contribution { Id = anotherPaymentId, CampaignId = previousCampaignId, MemberId = deceasedId, Amount = 300, PaymentStatus = PaymentStatus.Paid, DateOfContribution = DateTime.UtcNow });
            db.RefreshTokens.Add(new RefreshToken { Id = Guid.NewGuid(), UserId = deceasedId, TokenHash = "hash" });
            db.UnpaidContributionLogs.Add(new UnpaidContributionLog { Id = Guid.NewGuid(), MemberId = deceasedId, CampaignId = previousCampaignId });
            await db.SaveChangesAsync();
        }

        string path = $"/api/v1/campaigns/{deathCampaignId}/delete-deceased-member";
        var confirmed = new { FamilyContactedAndFundsSettled = true, ConfirmPermanentDeletion = true };
        Authenticate(client, MemberId, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        Authenticate(client, AdminId, true);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync(path, new { FamilyContactedAndFundsSettled = false, ConfirmPermanentDeletion = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/v1/campaigns/{otherClaimId}/delete-deceased-member", confirmed)).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.Members.AnyAsync(m => m.Id == deceasedId));
            (await db.Campaigns.SingleAsync(c => c.Id == deathCampaignId)).Status = Status.Closed;
            (await db.Members.SingleAsync(m => m.Id == deceasedId)).IsActive = true;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.Members.SingleAsync(m => m.Id == deceasedId)).IsActive = false;
            db.Claims.Add(new TogoleseSolidarity.Domain.Entities.Claim
            {
                Id = anotherDeathCampaignId, MemberId = deceasedId, ClaimType = ClaimType.Death, Name = "Another memorial"
            });
            db.Campaigns.Add(new Campaign
            {
                Id = anotherDeathCampaignId, CampaignName = "Another memorial", ClaimType = ClaimType.Death,
                Status = Status.Opened, StartDate = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.Members.AnyAsync(m => m.Id == deceasedId));
            Assert.True(await db.Claims.AnyAsync(c => c.Id == anotherDeathCampaignId));
            (await db.Campaigns.SingleAsync(c => c.Id == anotherDeathCampaignId)).Status = Status.Closed;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync(path, confirmed)).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await db.Members.AnyAsync(m => m.Id == deceasedId));
            Assert.True(await db.Members.AnyAsync(m => m.Id == MemberId && m.IsActive));
            Assert.False(await db.Claims.AnyAsync(c => c.MemberId == deceasedId));
            Assert.False(await db.RefreshTokens.AnyAsync(t => t.UserId == deceasedId));
            Assert.False(await db.UnpaidContributionLogs.AnyAsync(l => l.MemberId == deceasedId));
            var archived = await db.Contributions.SingleAsync(c => c.Id == deceasedPaymentId);
            Assert.Null(archived.MemberId);
            Assert.NotNull(archived.ArchivedContributorId);
            Assert.Equal(archived.ArchivedContributorId, (await db.Contributions.SingleAsync(c => c.Id == anotherPaymentId)).ArchivedContributorId);
            Assert.Equal(700, archived.Amount);
            Assert.Equal("Deceased", archived.ArchivedFirstName);
            Assert.True(await db.Contributions.AnyAsync(c => c.Id == livingPaymentId && c.MemberId == MemberId && c.Amount == 1500));
            Assert.Equal("Deceased Person", (await db.Campaigns.SingleAsync(c => c.Id == deathCampaignId)).BeneficiaryName);
            Assert.Equal("Deceased Person", (await db.Campaigns.SingleAsync(c => c.Id == otherClaimId)).BeneficiaryName);
        }

        Authenticate(client, MemberId, false);
        using var history = await client.GetAsync($"/api/v1/members/{MemberId}");
        Assert.Equal(HttpStatusCode.OK, history.StatusCode);
        Assert.Contains(livingPaymentId.ToString(), await history.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        using var campaign = await client.GetAsync($"/api/v1/campaigns/{deathCampaignId}");
        Assert.Contains("Deceased Person", await campaign.Content.ReadAsStringAsync());
        using var priorCampaign = await client.GetAsync($"/api/v1/members/campaigns/{previousCampaignId}/paid-unpaid-members");
        string previousJson = await priorCampaign.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, priorCampaign.StatusCode);
        Assert.Contains("Deceased", previousJson);
        Assert.Contains("700", previousJson);
        using var previous = System.Text.Json.JsonDocument.Parse(previousJson);
        Assert.Equal(1000, previous.RootElement.GetProperty("totalAmount").GetDecimal());
        Assert.Single(previous.RootElement.GetProperty("paidMembers").GetProperty("$values").EnumerateArray());
    }

    [Fact]
    public async Task DeathCampaignCreation_RejectsStandaloneClaim_AndOnlyDeactivatesAfterCampaignIsCreated()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Authenticate(client, AdminId, true);

        using var standalone = await client.PostAsJsonAsync("/api/v1/claims/create-claim", new
        {
            MemberFirstName = "Bob", MemberLastName = "Member", Name = "Memorial", ClaimType = ClaimType.Death
        });
        Assert.Equal(HttpStatusCode.BadRequest, standalone.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Campaigns.Add(new Campaign { Id = Guid.NewGuid(), CampaignName = "Memorial", Status = Status.Opened });
            await db.SaveChangesAsync();
        }

        var request = new
        {
            CampaignName = "Memorial", FullName = "Bob Member", ClaimType = ClaimType.Death,
            StartDate = DateTime.UtcNow, Description = "Community support"
        };
        using var failure = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
        Assert.Equal(HttpStatusCode.InternalServerError, failure.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            Assert.True(member.IsActive);
            Assert.True(member.IsEligibleToClaim);
            Assert.Equal(2, member.TotalClaimRemain);
            Assert.False(await db.Claims.AnyAsync(c => c.MemberId == MemberId));
            (await db.Campaigns.SingleAsync(c => c.CampaignName == "Memorial")).Status = Status.Closed;
            await db.SaveChangesAsync();
        }

        using var success = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
        Assert.True(success.StatusCode == HttpStatusCode.Created,
            $"Expected Created, got {success.StatusCode}: {await success.Content.ReadAsStringAsync()}");
        using var verification = factory.Services.CreateScope();
        var stored = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var deceased = await stored.Members.SingleAsync(m => m.Id == MemberId);
        Assert.False(deceased.IsActive);
        Assert.False(deceased.IsEligibleToClaim);
        Assert.Equal(0, deceased.TotalClaimRemain);
        var claim = await stored.Claims.SingleAsync(c => c.MemberId == MemberId);
        Assert.True(await stored.Campaigns.AnyAsync(c => c.Id == claim.Id && c.Status == Status.Opened));
    }

    [Fact]
    public async Task DisabilityCampaignCreation_FailureDoesNotConsumeClaim_AndSuccessKeepsMemberActive()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Authenticate(client, AdminId, true);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Campaigns.Add(new Campaign { Id = Guid.NewGuid(), CampaignName = "Support", Status = Status.Opened });
            await db.SaveChangesAsync();
        }

        var request = new
        {
            CampaignName = "Support", FullName = "Bob Member", ClaimType = ClaimType.Disability,
            StartDate = DateTime.UtcNow, Description = "Community support"
        };
        using var failure = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
        Assert.Equal(HttpStatusCode.InternalServerError, failure.StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(2, (await db.Members.SingleAsync(m => m.Id == MemberId)).TotalClaimRemain);
            Assert.False(await db.Claims.AnyAsync(c => c.MemberId == MemberId));
            (await db.Campaigns.SingleAsync(c => c.CampaignName == "Support")).Status = Status.Closed;
            await db.SaveChangesAsync();
        }

        using var success = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
        Assert.Equal(HttpStatusCode.Created, success.StatusCode);
        using var verification = factory.Services.CreateScope();
        var stored = verification.ServiceProvider.GetRequiredService<AppDbContext>();
        var member = await stored.Members.SingleAsync(m => m.Id == MemberId);
        Assert.True(member.IsActive);
        Assert.Equal(1, member.TotalClaimRemain);
        var claim = await stored.Claims.SingleAsync(c => c.MemberId == MemberId);
        Assert.Equal(ClaimType.Disability, claim.ClaimType);
        Assert.True(await stored.Campaigns.AnyAsync(c => c.Id == claim.Id));
    }

    [SqlServerFact]
    public async Task DeathCampaignCreation_SqlServerFailure_RollsBackClaimAndMember()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("TOGO_TEST_SQLSERVER"))
        {
            InitialCatalog = $"TogoCampaignTest_{Guid.NewGuid():N}"
        };
        using var factory = CreateFactory(connection.ConnectionString);
        using var client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            await db.Database.MigrateAsync();
            await Seed(factory);
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE [Campaigns] ADD CONSTRAINT [CK_CampaignTest] CHECK ([CampaignName] <> N'Blocked memorial')");
            Authenticate(client, AdminId, true);
            var request = new
            {
                CampaignName = "Blocked memorial", FullName = "Bob Member", ClaimType = ClaimType.Death,
                StartDate = DateTime.UtcNow, Description = "Community support"
            };
            using var response = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            db.ChangeTracker.Clear();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            Assert.True(member.IsActive);
            Assert.True(member.IsEligibleToClaim);
            Assert.Equal(2, member.TotalClaimRemain);
            Assert.False(await db.Claims.AnyAsync(c => c.MemberId == MemberId));
            Assert.False(await db.Campaigns.AnyAsync(c => c.CampaignName == "Blocked memorial"));

            await db.Database.ExecuteSqlRawAsync("ALTER TABLE [Campaigns] DROP CONSTRAINT [CK_CampaignTest]");
            using var retry = await client.PostAsJsonAsync("/api/v1/campaigns/create-campaign", request);
            Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
            db.ChangeTracker.Clear();
            Assert.False((await db.Members.SingleAsync(m => m.Id == MemberId)).IsActive);
            var claim = await db.Claims.SingleAsync(c => c.MemberId == MemberId);
            Assert.True(await db.Campaigns.AnyAsync(c => c.Id == claim.Id));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [SqlServerFact]
    public async Task DeceasedMemberDeletion_SqlServerMigrationAndTransaction_PreservePayments()
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("TOGO_TEST_SQLSERVER"))
        {
            InitialCatalog = $"TogoDeletionTest_{Guid.NewGuid():N}"
        };
        using var factory = CreateFactory(connection.ConnectionString);
        using var client = factory.CreateClient();
        using var setup = factory.Services.CreateScope();
        var db = setup.ServiceProvider.GetRequiredService<AppDbContext>();
        try
        {
            await db.Database.MigrateAsync();
            await Seed(factory);
            Guid deceasedId = Guid.NewGuid();
            Guid campaignId = Guid.NewGuid();
            Guid paymentId = Guid.NewGuid();
            db.Members.Add(new Member { Id = deceasedId, FirstName = "Test", LastName = "Person", IsActive = false });
            db.Claims.Add(new TogoleseSolidarity.Domain.Entities.Claim { Id = campaignId, MemberId = deceasedId, ClaimType = ClaimType.Death, Name = "Memorial" });
            db.Campaigns.Add(new Campaign { Id = campaignId, CampaignName = "Memorial", ClaimType = ClaimType.Death, Status = Status.Closed });
            db.Contributions.Add(new Contribution { Id = paymentId, CampaignId = campaignId, MemberId = deceasedId, Amount = 123, PaymentStatus = PaymentStatus.Paid });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            await db.Database.ExecuteSqlRawAsync("CREATE TABLE [DeletionTestBlocker] ([MemberId] uniqueidentifier NOT NULL REFERENCES [Members]([Id]));");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO [DeletionTestBlocker] ([MemberId]) VALUES ({deceasedId})");
            Authenticate(client, AdminId, true);
            string path = $"/api/v1/campaigns/{campaignId}/delete-deceased-member";
            var confirmed = new { FamilyContactedAndFundsSettled = true, ConfirmPermanentDeletion = true };
            using (var failureScope = factory.Services.CreateScope())
            {
                var service = failureScope.ServiceProvider.GetRequiredService<TogoleseSolidarity.Application.Services.IDeathCampaignContactService>();
                await Assert.ThrowsAsync<DbUpdateException>(() => service.DeleteMemberAsync(campaignId, AdminId, CancellationToken.None));
            }

            db.ChangeTracker.Clear();
            Assert.True(await db.Members.AnyAsync(m => m.Id == deceasedId));
            Assert.True(await db.Claims.AnyAsync(c => c.Id == campaignId));
            Assert.Equal(deceasedId, (await db.Contributions.SingleAsync(c => c.Id == paymentId)).MemberId);
            await db.Database.ExecuteSqlRawAsync("DROP TABLE [DeletionTestBlocker]");
            using var success = await client.PostAsJsonAsync(path, confirmed);
            Assert.Equal(HttpStatusCode.NoContent, success.StatusCode);
            db.ChangeTracker.Clear();
            Assert.False(await db.Members.AnyAsync(m => m.Id == deceasedId));
            var payment = await db.Contributions.SingleAsync(c => c.Id == paymentId);
            Assert.Null(payment.MemberId);
            Assert.Equal(123, payment.Amount);
            Assert.Equal("Test Person", (await db.Campaigns.SingleAsync(c => c.Id == campaignId)).BeneficiaryName);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private sealed class SqlServerFactAttribute : FactAttribute
    {
        public SqlServerFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TOGO_TEST_SQLSERVER")))
                Skip = "Set TOGO_TEST_SQLSERVER to an isolated SQL Server test instance.";
        }
    }

    [Fact]
    public async Task DeathCampaignContact_IsRestrictedToAdministrators()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Guid deceasedId = Guid.NewGuid();
        Guid campaignId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Members.Add(new Member
            {
                Id = deceasedId, FirstName = "Deceased", LastName = "Member", IsActive = false,
                NextOfKin = "Bob Member", NextOfKinContact = "contact-value"
            });
            db.Claims.Add(new TogoleseSolidarity.Domain.Entities.Claim
            {
                Id = campaignId, MemberId = deceasedId, ClaimType = ClaimType.Death,
                Name = "Memorial", NextOfKinName = "Bob Member", NextOfKinContact = "contact-value"
            });
            db.Campaigns.Add(new Campaign { Id = campaignId, CampaignName = "Memorial", ClaimType = ClaimType.Death, Status = Status.Closed });
            await db.SaveChangesAsync();
        }

        string path = $"/api/v1/campaigns/{campaignId}/next-of-kin";
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(path)).StatusCode);
        Authenticate(client, MemberId, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
        Authenticate(client, AdminId, true);
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString());
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Bob Member", json.RootElement.GetProperty("nextOfKinName").GetString());
        Assert.Equal("contact-value", json.RootElement.GetProperty("nextOfKinContact").GetString());
        Assert.True(json.RootElement.GetProperty("campaignClosed").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/campaigns/{Guid.NewGuid()}/next-of-kin")).StatusCode);

        using var verification = factory.Services.CreateScope();
        Assert.True(await verification.ServiceProvider.GetRequiredService<AppDbContext>().Members.AnyAsync(m => m.Id == MemberId && m.IsActive));
    }

    [Fact]
    public async Task CampaignMembers_DoNotExposeNextOfKinOrClaimsToOrdinaryMembers()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Guid campaignId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            member.MembershipDate = DateTime.UtcNow.AddDays(-10);
            member.NextOfKin = "private kin";
            member.NextOfKinContact = "private contact";
            member.Address = "private address";
            db.Claims.Add(new TogoleseSolidarity.Domain.Entities.Claim
            {
                Id = Guid.NewGuid(), MemberId = MemberId, ClaimType = ClaimType.Disability,
                Name = "private claim", NextOfKinName = "private kin", NextOfKinContact = "private contact"
            });
            db.Campaigns.Add(new Campaign { Id = campaignId, CampaignName = "Community", StartDate = DateTime.UtcNow, Status = Status.Closed });
            db.UnpaidContributionLogs.Add(new UnpaidContributionLog { Id = Guid.NewGuid(), CampaignId = campaignId, MemberId = MemberId });
            await db.SaveChangesAsync();
        }
        Authenticate(client, MemberId, false);
        using var membersResponse = await client.GetAsync($"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members");
        Assert.Equal(HttpStatusCode.OK, membersResponse.StatusCode);
        string membersJson = await membersResponse.Content.ReadAsStringAsync();
        Assert.Contains("Bob", membersJson);
        Assert.DoesNotContain("private", membersJson);

        using var groupedResponse = await client.GetAsync("/api/v1/campaigns/unpaid-grouped");
        Assert.Equal(HttpStatusCode.OK, groupedResponse.StatusCode);
        string groupedJson = await groupedResponse.Content.ReadAsStringAsync();
        Assert.Contains("Bob", groupedJson);
        Assert.DoesNotContain("private", groupedJson);
    }

    [Fact]
    public async Task InactiveMember_CannotSignInOrUseExistingAccessToken()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        const string password = "StrongPassword123!";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            member.PasswordHash = new PasswordHasher<Member>().HashPassword(member, password);
            await db.SaveChangesAsync();
        }

        using var login = await client.PostAsJsonAsync("/api/authentication/login", new { Email = "bob@example.test", Password = password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        using var loginJson = System.Text.Json.JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        string? refreshToken = loginJson.RootElement.GetProperty("refreshToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginJson.RootElement.GetProperty("accessToken").GetString());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/members/{MemberId}")).StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await db.Members.SingleAsync(m => m.Id == MemberId);
            member.IsActive = false;
            member.MustChangePassword = true;
            member.TemporaryPasswordExpiresAt = DateTime.UtcNow.AddHours(1);
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"/api/v1/members/{MemberId}")).StatusCode);
        client.DefaultRequestHeaders.Authorization = null;
        using var inactiveLogin = await client.PostAsJsonAsync("/api/authentication/login", new { Email = "bob@example.test", Password = password });
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveLogin.StatusCode);
        using var refresh = await client.PostAsJsonAsync("/api/authentication/refresh", new { RefreshToken = refreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        using var reset = await client.PostAsJsonAsync("/api/authentication/complete-temporary-password", new
        {
            Email = "bob@example.test", TemporaryPassword = password, NewPassword = "AnotherPassword123!", ConfirmPassword = "AnotherPassword123!"
        });
        Assert.Equal(HttpStatusCode.BadRequest, reset.StatusCode);
    }

    [Fact]
    public async Task RealJwt_Authorization_Grant_Revoke_AndLastAdminProtection()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        await Seed(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Authenticate(client, MemberId, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/administrators/members")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/administrators/{MemberId}", new { IsAdmin = true })).StatusCode);
        Authenticate(client, MemberId, true);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/members/{AdminId}")).StatusCode);

        Authenticate(client, AdminId, true);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/administrators/members?search=bob%40example.test")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/v1/administrators/{MemberId}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/v1/administrators/{AdminId}", new { IsAdmin = false })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/v1/administrators/{MemberId}", new { IsAdmin = true })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync($"/api/v1/administrators/{AdminId}", new { IsAdmin = false })).StatusCode);

        // The original, still-valid admin JWT must no longer work, even on older endpoints.
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/members")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"/api/v1/members/{MemberId}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/v1/administrators/{AdminId}", new { IsAdmin = true })).StatusCode);

        // Promotion requires a newly issued token with the admin claim.
        Authenticate(client, MemberId, false);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Authenticate(client, MemberId, true);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/administrators")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/v1/administrators/{MemberId}", new { IsAdmin = false })).StatusCode);
    }

    [Fact]
    public async Task MemberMappingsAndStaleUpdates_CannotChangeAdministratorPrivileges()
    {
        var input = new MemberToAdd { FirstName = "Bob", LastName = "Member", IsAdmin = true };
        Assert.False(DtoMapper.ToMember(input).IsAdmin);
        var existing = new Member { IsAdmin = false };
        DtoMapper.Apply(input, existing);
        Assert.False(existing.IsAdmin);
        existing.IsAdmin = true;
        input.IsAdmin = false;
        DtoMapper.Apply(input, existing);
        Assert.True(existing.IsAdmin);

        using var factory = CreateFactory();
        await Seed(factory);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var repository = new MemberRepository(db, Options.Create(new JwtOptions()));
        var stale = await db.Members.AsNoTracking().SingleAsync(m => m.Id == MemberId);
        var actual = await db.Members.SingleAsync(m => m.Id == MemberId);
        actual.IsAdmin = true;
        await db.SaveChangesAsync();
        stale.FirstName = "Updated";
        await repository.UpdateMember(stale);
        db.ChangeTracker.Clear();
        Assert.True((await db.Members.SingleAsync(m => m.Id == MemberId)).IsAdmin);

        var onlyAdmin = await db.Members.AsNoTracking().SingleAsync(m => m.Id == AdminId);
        actual = await db.Members.SingleAsync(m => m.Id == MemberId);
        actual.IsAdmin = false;
        await db.SaveChangesAsync();
        onlyAdmin.IsActive = false;
        await Assert.ThrowsAsync<LastAdministratorException>(() => repository.UpdateMemberWithStatus(onlyAdmin));

        db.ChangeTracker.Clear();
        var claimRepository = new ClaimRepository(db, new CampaignRepository(db));
        await Assert.ThrowsAsync<LastAdministratorException>(() => claimRepository.CreateClaimAsync(
            new TogoleseSolidarity.Domain.Entities.Claim { MemberId = AdminId, ClaimType = ClaimType.Death, Name = "Death" }));

        // A stale ordinary update cannot reactivate an inactive administrator.
        db.ChangeTracker.Clear();
        var inactive = await db.Members.SingleAsync(m => m.Id == MemberId);
        inactive.IsAdmin = true;
        inactive.IsActive = false;
        await db.SaveChangesAsync();
        stale.IsActive = true;
        await repository.UpdateMember(stale);
        db.ChangeTracker.Clear();
        Assert.False((await db.Members.SingleAsync(m => m.Id == MemberId)).IsActive);
    }
}