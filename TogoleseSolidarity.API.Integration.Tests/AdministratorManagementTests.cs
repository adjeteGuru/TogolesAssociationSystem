using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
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
        "ConnectionStrings__WebConnectionString", "JwtOptions__SigningkeySecret", "JwtOptions__Issuer", "JwtOptions__Audience"
    }.ToDictionary(key => key, Environment.GetEnvironmentVariable);

    public void Dispose()
    {
        foreach (var item in originalEnvironment) Environment.SetEnvironmentVariable(item.Key, item.Value);
    }

    private static WebApplicationFactory<Program> CreateFactory()
    {
        // The API reads these values before deferred test-host configuration is applied.
        Environment.SetEnvironmentVariable("ConnectionStrings__WebConnectionString", "Server=unused;Database=unused;");
        Environment.SetEnvironmentVariable("JwtOptions__SigningkeySecret", Convert.ToBase64String(Key));
        Environment.SetEnvironmentVariable("JwtOptions__Issuer", Issuer);
        Environment.SetEnvironmentVariable("JwtOptions__Audience", Issuer);
        string database = Guid.NewGuid().ToString();
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtOptions:SigningkeySecret"] = Convert.ToBase64String(Key),
                ["JwtOptions:Issuer"] = Issuer,
                ["JwtOptions:Audience"] = Issuer,
                ["ConnectionStrings:WebConnectionString"] = "Server=unused;Database=unused;"
            }));
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(database));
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
        var claimRepository = new ClaimRepository(db);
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