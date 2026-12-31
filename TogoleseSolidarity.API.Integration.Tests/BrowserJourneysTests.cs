using System.Collections.Concurrent;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;

namespace TogoleseSolidarity.API.Integration.Tests;

[Collection("Administrator environment")]
public class BrowserJourneysTests
{
    private const string DisabilityCampaignName = "Browser disability support";
    private const string MemorialCampaignName = "Browser memorial support";

    [LocalBrowserFact]
    public Task NewMember_CanRegisterCompleteProfileAndSignInAgain()
        => RegisterAndSignInAgainAsync(useMemberContact: false);

    [LocalBrowserFact]
    public Task NewMember_CanSelectAnOptedInMemberAsNextOfKin()
        => RegisterAndSignInAgainAsync(useMemberContact: true);

    private static async Task RegisterAndSignInAgainAsync(bool useMemberContact)
    {
        await using var environment = await BrowserTestEnvironment.StartAsync();
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });
        const string email = "browser-new-member@example.test";
        const string city = "Registration test city";
        const string phone = "07000000003";
        var unexpectedHosts = new ConcurrentQueue<string>();
        string profileUrl;
        string joinDate;
        string kinName = useMemberContact ? "Bob Member" : "Synthetic contact";
        string kinPhone = useMemberContact ? "07000000000" : "07000000004";

        if (useMemberContact)
        {
            await using var memberContext = await CreateLocalContextAsync(browser, environment, unexpectedHosts);
            var memberPage = await memberContext.NewPageAsync();
            await BrowserAuthentication.SignInAsync(memberPage, environment.WebAddress, BrowserTestEnvironment.MemberEmail);
            await memberPage.GetByRole(AriaRole.Button, new() { Name = "Share my next-of-kin contact details", Exact = true }).ClickAsync();
            await memberPage.GetByText("Sharing preference saved.", new() { Exact = true }).WaitForAsync();
        }

        await using (var context = await CreateLocalContextAsync(browser, environment, unexpectedHosts))
        {
            var page = await context.NewPageAsync();
            await page.GotoAsync(new Uri(environment.WebAddress, "register").AbsoluteUri);
            await page.GetByPlaceholder("First name", new() { Exact = true }).FillAsync("Nina");
            await page.GetByPlaceholder("Last name", new() { Exact = true }).FillAsync("Newmember");
            await page.GetByPlaceholder("Tel", new() { Exact = true }).FillAsync(phone);
            await page.GetByPlaceholder("your.email@example.com").FillAsync(email);
            await page.GetByPlaceholder("Password", new() { Exact = true }).FillAsync(BrowserTestEnvironment.Password);
            await page.GetByPlaceholder("Confirm", new() { Exact = true }).FillAsync(BrowserTestEnvironment.Password);
            await page.GetByRole(AriaRole.Button, new() { Name = "Create Account", Exact = true }).ClickAsync();

            await page.GetByText("One more step to complete your registration", new() { Exact = true }).WaitForAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).WaitForAsync();
            ILocator ProfileField(string name) => page.Locator(".form-group")
                .Filter(new() { Has = page.GetByText(name, new() { Exact = true }) }).Locator("input");

            Assert.Equal(email, await page.Locator("#Email").InputValueAsync());
            Assert.Equal(phone, await ProfileField("Telephone").InputValueAsync());
            joinDate = await page.Locator("#MembershipDate").InputValueAsync();
            Assert.NotEmpty(joinDate);

            await page.Locator("#Title").FillAsync("Ms");
            await page.Locator("#kin-search").FillAsync("Member Bo");
            await page.GetByRole(AriaRole.Button, new() { Name = "Search", Exact = true }).ClickAsync();
            if (useMemberContact)
            {
                await page.GetByRole(AriaRole.Button, new() { Name = $"Use {kinName} ({kinPhone})", Exact = true }).ClickAsync();
                Assert.Equal(kinName, await page.Locator("#NextOfKin").InputValueAsync());
                Assert.Equal(kinPhone, await page.Locator("#NextOfKinContact").InputValueAsync());
            }
            else
            {
                await page.GetByText("No shareable contact matched.", new() { Exact = false }).WaitForAsync();
                await ProfileField("Next of kin").FillAsync(kinName);
                await ProfileField("Next of kin contact").FillAsync(kinPhone);
            }
            await ProfileField("Relationship to you").FillAsync("Family");
            await page.Locator("#Address").FillAsync("Test address");
            await page.Locator("#Postcode").FillAsync("TE1 1ST");
            await page.Locator("#City").FillAsync(city);
            await page.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true }).ClickAsync();
            await page.WaitForURLAsync("**/memberdetail/**");
            await page.GetByRole(AriaRole.Heading, new() { Name = "Nina Newmember", Exact = true }).WaitForAsync();
            profileUrl = page.Url;
            await BrowserAuthentication.SignOutAsync(page);
        }

        await using var returningContext = await CreateLocalContextAsync(browser, environment, unexpectedHosts);
        var returningPage = await returningContext.NewPageAsync();
        await BrowserAuthentication.SignInAsync(returningPage, environment.WebAddress, email);
        await returningPage.GetByRole(AriaRole.Heading, new() { Name = "Nina Newmember", Exact = true }).WaitForAsync();
        Assert.Equal(profileUrl, returningPage.Url);
        Assert.Equal(city, await returningPage.Locator("#City").InputValueAsync());
        Assert.Equal(joinDate, await returningPage.Locator("#MembershipDate").InputValueAsync());
        Assert.Equal(kinName, await returningPage.Locator(".form-group").Filter(new() { Has = returningPage.GetByText("Next of kin", new() { Exact = true }) }).Locator("input").InputValueAsync());
        Assert.Equal(kinPhone, await returningPage.Locator(".form-group").Filter(new() { Has = returningPage.GetByText("Next of kin contact", new() { Exact = true }) }).Locator("input").InputValueAsync());
        await NavigateAndCheckAsync(returningPage, "/memberlist", "Access Denied");
        Assert.Empty(unexpectedHosts);
    }

    [LocalBrowserFact]
    public async Task AdminAndMember_CanSignInAndNavigateTheirPages()
    {
        await using var environment = await BrowserTestEnvironment.StartAsync();
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });

        foreach (bool isAdmin in new[] { true, false })
        {
            var unexpectedHosts = new ConcurrentQueue<string>();
            await using var context = await CreateLocalContextAsync(browser, environment, unexpectedHosts);

            var page = await context.NewPageAsync();
            var pageErrors = new ConcurrentQueue<string>();
            var consoleErrors = new ConcurrentQueue<string>();
            var failedRequests = new ConcurrentQueue<string>();
            page.PageError += (_, error) => pageErrors.Enqueue(error);
            page.Console += (_, message) =>
            {
                if (message.Type == "error") consoleErrors.Enqueue(message.Text);
            };
            page.Response += (_, response) =>
            {
                var uri = new Uri(response.Url);
                if (uri.IsLoopback && response.Status >= 400)
                    failedRequests.Enqueue($"{response.Status} {uri.AbsolutePath}");
            };
            try
            {
                await page.GotoAsync(new Uri(environment.WebAddress, "register").AbsoluteUri);
                await page.GetByText("Create Your Account").WaitForAsync();
                await page.GotoAsync(new Uri(environment.WebAddress, "memberlist").AbsoluteUri);
                await page.GetByText("Please log in to access this resource").WaitForAsync();
                await BrowserAuthentication.SignInAsync(page, environment.WebAddress,
                    isAdmin ? BrowserTestEnvironment.AdminEmail : BrowserTestEnvironment.MemberEmail);
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Sign-in failed. Browser errors: {string.Join("; ", pageErrors)}. Console: {string.Join("; ", consoleErrors)}. Failed requests: {string.Join("; ", failedRequests)}.",
                    exception);
            }

            await page.GetByRole(AriaRole.Link, new() { Name = "Home", Exact = true }).ClickAsync();
            await page.WaitForURLAsync(isAdmin ? "**/memberlist" : "**/memberdetail");
            try
            {
                await page.GetByText(isAdmin ? "Member Directory" : "Bob Member", new() { Exact = false }).First.WaitForAsync(new() { Timeout = 10000 });
            }
            catch (TimeoutException exception)
            {
                throw new InvalidOperationException(
                    $"Home page was {page.Url}: {await page.Locator("body").InnerTextAsync()}. Browser errors: {string.Join("; ", pageErrors)}. Console: {string.Join("; ", consoleErrors)}. Failed requests: {string.Join("; ", failedRequests)}.",
                    exception);
            }

            foreach (var (path, expectedText) in CommonPages(environment, isAdmin))
                await NavigateAndCheckAsync(page, path, expectedText);

            if (!isAdmin)
            {
                await NavigateAndCheckAsync(page, "/memberdetail", "Bob Member");
                await page.Locator("#City").FillAsync("Updated test city");
                await page.GetByRole(AriaRole.Button, new() { Name = "Update Details" }).ClickAsync();
                try
                {
                    await page.GetByText("Bob Member is updated successfully").First.WaitForAsync(new() { Timeout = 10000 });
                }
                catch (TimeoutException exception)
                {
                    throw new InvalidOperationException(
                        $"Profile update failed: {await page.Locator("body").InnerTextAsync()}. Console: {string.Join("; ", consoleErrors)}. Failed requests: {string.Join("; ", failedRequests)}.",
                        exception);
                }
                await page.ReloadAsync();
                await page.GetByText("Bob Member", new() { Exact = false }).First.WaitForAsync();
                Assert.Equal("Updated test city", await page.Locator("#City").InputValueAsync());
            }

            await NavigateAndCheckAsync(page, "/", isAdmin ? "Member Directory" : "Access Denied");
            await NavigateAndCheckAsync(page, "/contributionreport", "Browser test campaign");
            await page.ReloadAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            Assert.EndsWith("/contributionreport", page.Url);
            await page.GetByText("Browser test campaign").First.WaitForAsync();

            foreach (var (path, expectedText) in AdministratorPages(environment))
                await NavigateAndCheckAsync(page, path, isAdmin ? expectedText : "Access Denied");

            if (isAdmin)
            {
                await NavigateAndCheckAsync(page, "/contributionreport", "Browser test campaign");
                await CreateMemberCampaignAsync(page, DisabilityCampaignName, ClaimType.Disability, "Bob Member");
                await CreateMemberCampaignAsync(page, MemorialCampaignName, ClaimType.Death, "Pat Memorial");
                await CreateEventCampaignAsync(page);
            }
            else
            {
                await NavigateAndCheckAsync(page, "/contributionreport", "Annual browser test event");
                await CheckOpenMemberCampaignAsync(page, DisabilityCampaignName, ClaimType.Disability);
                await CheckOpenMemberCampaignAsync(page, MemorialCampaignName, ClaimType.Death);
                Assert.Equal(0, await page.GetByRole(AriaRole.Button, new() { Name = "Add New Campaign", Exact = true }).CountAsync());
            }

            Assert.Empty(unexpectedHosts);
            Assert.Empty(pageErrors);
            await BrowserAuthentication.SignOutAsync(page);
        }
    }

    private static async Task<IBrowserContext> CreateLocalContextAsync(
        IBrowser browser, BrowserTestEnvironment environment, ConcurrentQueue<string> unexpectedHosts)
    {
        var context = await browser.NewContextAsync(new BrowserNewContextOptions { IgnoreHTTPSErrors = true });
        await context.RouteAsync("**/*", async route =>
        {
            var uri = new Uri(route.Request.Url);
            if (uri.IsLoopback && (uri.Port == environment.WebAddress.Port || uri.Port == environment.ApiAddress.Port))
            {
                await route.ContinueAsync();
                return;
            }

            if (!uri.Host.Equals("cdn.jsdelivr.net", StringComparison.OrdinalIgnoreCase))
                unexpectedHosts.Enqueue(uri.Host);
            await route.AbortAsync();
        });
        return context;
    }

    private static async Task CreateMemberCampaignAsync(IPage page, string name, ClaimType claimType, string memberName)
    {
        await page.GetByRole(AriaRole.Button, new() { Name = "Add New Campaign", Exact = true }).ClickAsync();
        await page.WaitForURLAsync("**/campaincreate");
        await page.Locator("#memberFullName").SelectOptionAsync(memberName);
        await page.Locator("#name").FillAsync(name);
        await page.Locator("#claimType").SelectOptionAsync(claimType.ToString());
        await page.Locator("#status").SelectOptionAsync(nameof(Status.Opened));
        await page.Locator("#desc").FillAsync("Synthetic member support campaign");
        await page.Locator("#amount").FillAsync("10");
        await page.Locator("#startDate").FillAsync(DateTime.UtcNow.ToString("yyyy-MM-dd"));
        var response = await page.RunAndWaitForResponseAsync(
            () => page.GetByRole(AriaRole.Button, new() { Name = "Create Campaign", Exact = true }).ClickAsync(),
            response => response.Request.Method == "POST" &&
                new Uri(response.Url).AbsolutePath == "/api/v1/campaigns/create-campaign");
        Assert.True(response.Status == 201, $"Creating {claimType} campaign returned HTTP {response.Status}: {await response.TextAsync()}");
        await page.WaitForURLAsync("**/contributionreport");
        await CheckOpenMemberCampaignAsync(page, name, claimType);
    }

    private static async Task CheckOpenMemberCampaignAsync(IPage page, string name, ClaimType claimType)
    {
        var card = page.Locator(".campaign-card").Filter(new() { Has = page.GetByText(name, new() { Exact = true }) });
        await card.GetByText(claimType.ToString(), new() { Exact = true }).WaitForAsync();
        await card.GetByText(nameof(Status.Opened), new() { Exact = true }).WaitForAsync();
    }

    private static async Task CreateEventCampaignAsync(IPage page)
    {
        await NavigateAndCheckAsync(page, "/campaign-settings", "Campaign Settings");
        await page.Locator("#enable-events").CheckAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Save Settings" }).ClickAsync();
        await page.GetByText("Campaign settings saved.").WaitForAsync();
        await NavigateAndCheckAsync(page, "/event-campaign-create", "Create Event Campaign");
        await page.Locator("#event-name").FillAsync("Annual browser test event");
        await page.Locator("#event-amount").FillAsync("10");
        await page.Locator("#event-description").FillAsync("Synthetic association event");
        await page.Locator("#event-start").FillAsync(DateTime.UtcNow.ToString("yyyy-MM-dd"));
        await page.Locator("#event-date").FillAsync(DateTime.UtcNow.AddDays(10).ToString("yyyy-MM-dd"));
        await page.GetByRole(AriaRole.Button, new() { Name = "Create Campaign", Exact = true }).ClickAsync();
        await page.WaitForURLAsync("**/contributionreport");
        await page.GetByText("Annual browser test event").First.WaitForAsync();
    }

    private static IEnumerable<(string Path, string Text)> CommonPages(BrowserTestEnvironment environment, bool isAdmin)
    {
        Guid memberId = isAdmin ? BrowserTestEnvironment.AdminId : BrowserTestEnvironment.MemberId;
        yield return ("/aboutus", "Togo Diaspora");
        yield return ("/privacy", "Privacy information");
        yield return ("/contributionreport", "Campaign Reports");
        yield return ("/closed-campaign-history", "Closed Campaign History");
        yield return ("/unpaid-campaign-history", "Unpaid Campaign History");
        yield return ("/createmember", "draft privacy information");
        yield return ("/memberdetail", isAdmin ? "Alice Admin" : "Bob Member");
        yield return ($"/memberdetail/{memberId}/edit", isAdmin ? "Alice Admin" : "Bob Member");
        yield return ("/membershipcreate", "Make Contribution Payment");
        yield return ($"/membershipcreate/{memberId}/edit", "Make Contribution Payment");
        yield return ($"/campaigndetail/{BrowserTestEnvironment.CampaignId}/edit", "Browser test campaign");
        yield return ("/payment-failure", "PaymentFailure");
    }

    private static IEnumerable<(string Path, string Text)> AdministratorPages(BrowserTestEnvironment environment)
    {
        yield return ("/memberlist", "Member Directory");
        yield return ("/administrators", "Current administrators");
        yield return ("/campaign-settings", "Campaign Settings");
        yield return ("/event-campaign-create", "Create Event Campaign");
        yield return ("/campaincreate", "Create New Campaign");
        yield return ("/claimcreate", "Start a claim");
        yield return ($"/death-campaign-contact/{BrowserTestEnvironment.DeathCampaignId}", "Synthetic next of kin");
        yield return ("/test-cleanup", "Test Unpaid Membership Cleanup");
    }

    internal static class BrowserAuthentication
    {
        public static async Task SignInAsync(IPage page, Uri webAddress, string email)
        {
            await page.GotoAsync(new Uri(webAddress, "authentication/login").AbsoluteUri);
            await page.Locator("input[autocomplete='username']").FillAsync(email);
            await page.GetByPlaceholder("Enter your password", new() { Exact = true }).FillAsync(BrowserTestEnvironment.Password);
            await page.GetByRole(AriaRole.Button, new() { Name = "Sign In", Exact = true }).ClickAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).WaitForAsync();
            await page.WaitForURLAsync("**/memberdetail/**");
        }

        public static async Task SignOutAsync(IPage page)
        {
            await page.GetByRole(AriaRole.Button, new() { Name = "Log out" }).ClickAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Log in" }).WaitForAsync();
        }
    }

    private static async Task NavigateAndCheckAsync(IPage page, string path, string expectedText)
    {
        await page.EvaluateAsync("""
            path => {
                const link = document.createElement('a');
                link.id = 'browser-test-navigation';
                link.href = path;
                link.textContent = 'Test navigation';
                document.body.appendChild(link);
            }
            """, path);
        await page.Locator("#browser-test-navigation").ClickAsync();
        await page.Locator("#browser-test-navigation").EvaluateAsync("element => element.remove()");
        await page.WaitForURLAsync($"**{path}");
        try
        {
            await page.Locator("body").GetByText(expectedText, new() { Exact = false }).First.WaitForAsync(new() { Timeout = 10000 });
        }
        catch (TimeoutException exception)
        {
            throw new InvalidOperationException(
                $"Expected '{expectedText}' at {path}, but page was: {await page.Locator("body").InnerTextAsync()}", exception);
        }
        Assert.False(await page.Locator("#blazor-error-ui").IsVisibleAsync(), $"Blazor error UI on {path}.");
    }
}

public sealed class LocalBrowserFactAttribute : FactAttribute
{
    public LocalBrowserFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("TOGO_BROWSER_TESTS") != "1")
            Skip = "Set TOGO_BROWSER_TESTS=1 to run isolated LocalDB and browser tests.";
    }
}

internal sealed class BrowserTestEnvironment : IAsyncDisposable
{
    public const string AdminEmail = "browser-admin@example.test";
    public const string MemberEmail = "browser-member@example.test";
    public const string Password = "BrowserTest123!";
    public static readonly Guid AdminId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb001");
    public static readonly Guid MemberId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb002");
    public static readonly Guid CampaignId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb003");
    public static readonly Guid DeathCampaignId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb004");
    private static readonly Guid DeceasedId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb005");

    private readonly string connectionString = new SqlConnectionStringBuilder
    {
        DataSource = @"(localdb)\MSSQLLocalDB",
        InitialCatalog = $"TogoBrowserTest_{Guid.NewGuid():N}",
        IntegratedSecurity = true,
        TrustServerCertificate = true,
        Pooling = false
    }.ConnectionString;
    private readonly Dictionary<string, string?> originalEnvironment = new();
    private WebApplication? frontend;
    private WebApplicationFactory<Program>? api;
    private bool mayDeleteDatabase;

    public Uri WebAddress { get; private set; } = null!;
    public Uri ApiAddress { get; private set; } = null!;

    public static async Task<BrowserTestEnvironment> StartAsync()
    {
        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("The browser test requires Windows SQL Server LocalDB.");

        var environment = new BrowserTestEnvironment();
        try
        {
            await environment.InitializeAsync();
            return environment;
        }
        catch (Exception initializationError)
        {
            try
            {
                await environment.DisposeAsync();
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException("Browser test initialization and cleanup both failed.", initializationError, cleanupError);
            }
            throw;
        }
    }

    private async Task InitializeAsync()
    {
        string repository = FindRepositoryRoot();
        string webRoot = Path.Combine(repository, "TogoleseSolidarity.Web", "bin", "BrowserTests", "publish", "wwwroot");
        if (!File.Exists(Path.Combine(webRoot, "index.html")))
            throw new InvalidOperationException("Publish the frontend to bin\\BrowserTests\\publish before running browser tests.");

        var sql = new SqlConnectionStringBuilder(connectionString);
        var master = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        await using (var connection = new SqlConnection(master.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_ID(@name)";
            command.Parameters.AddWithValue("@name", sql.InitialCatalog);
            object? existing = await command.ExecuteScalarAsync();
            if (existing is not null && existing is not DBNull)
                throw new InvalidOperationException("The generated test database already exists.");
        }

        mayDeleteDatabase = true;
        await using (var db = CreateDatabaseContext())
        {
            await db.Database.MigrateAsync();
            var hasher = new PasswordHasher<Member>();
            var admin = CreateMember(AdminId, "Alice", "Admin", AdminEmail, true);
            var member = CreateMember(MemberId, "Bob", "Member", MemberEmail, false);
            admin.PasswordHash = hasher.HashPassword(admin, Password);
            member.PasswordHash = hasher.HashPassword(member, Password);
            var deceased = CreateMember(DeceasedId, "Deceased", "Test", "deceased@example.test", false);
            deceased.IsActive = false;
            var memorialBeneficiary = CreateMember(Guid.NewGuid(), "Pat", "Memorial", "browser-memorial@example.test", false);
            db.Members.AddRange(admin, member, deceased, memorialBeneficiary);
            db.Campaigns.AddRange(new Campaign
            {
                Id = CampaignId,
                CampaignName = "Browser test campaign",
                Description = "Synthetic campaign for browser tests",
                ClaimType = ClaimType.Disability,
                StartDate = DateTime.UtcNow.Date,
                Status = Status.Opened
            }, new Campaign
            {
                Id = DeathCampaignId,
                CampaignName = "Browser memorial",
                Description = "Synthetic memorial for browser tests",
                ClaimType = ClaimType.Death,
                StartDate = DateTime.UtcNow.Date,
                Status = Status.Closed
            });
            db.Claims.Add(new TogoleseSolidarity.Domain.Entities.Claim
            {
                Id = DeathCampaignId, MemberId = DeceasedId, Name = "Browser memorial",
                ClaimType = ClaimType.Death, NextOfKinName = "Synthetic next of kin",
                NextOfKinContact = "07000000002"
            });
            await db.SaveChangesAsync();
        }

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Testing",
            WebRootPath = webRoot,
            ApplicationName = typeof(BrowserTestEnvironment).Assembly.FullName
        });
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        frontend = builder.Build();
        frontend.Use(async (context, next) =>
        {
            context.Response.Headers["Blazor-Environment"] = "Development";
            if (context.Request.Path == "/api-config.json")
            {
                await context.Response.WriteAsJsonAsync(new { ApiBaseUrl = ApiAddress.AbsoluteUri });
                return;
            }
            if (context.Request.Path == "/appsettings.json" || context.Request.Path == "/appsettings.Development.json")
            {
                await context.Response.WriteAsJsonAsync(new
                {
                    Community = new { Profile = "Togo", Togo = new { ApiBaseAddress = ApiAddress.AbsoluteUri } }
                });
                return;
            }
            await next();
        });
        var contentTypes = new FileExtensionContentTypeProvider();
        contentTypes.Mappings[".dat"] = "application/octet-stream";
        frontend.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypes });
        frontend.MapFallbackToFile("index.html");
        await frontend.StartAsync();
        WebAddress = Address(frontend.Services);

        SetEnvironment("Database__Provider", "SqlServer");
        SetEnvironment("ConnectionStrings__WebConnectionString", connectionString);
        SetEnvironment("JwtOptions__SigningkeySecret", Convert.ToBase64String(Encoding.UTF8.GetBytes("browser-test-only-signing-key-32-bytes")));
        SetEnvironment("JwtOptions__Issuer", "browser-tests");
        SetEnvironment("JwtOptions__Audience", "browser-tests");
        SetEnvironment("Cors__AllowedOrigins__0", "https://browser-test.invalid");
        SetEnvironment("APPLICATIONINSIGHTS_CONNECTION_STRING", "");
        SetEnvironment("AzureMonitor__ConnectionString", "");

        api = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Testing");
            host.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:WebConnectionString"] = connectionString,
                ["JwtOptions:SigningkeySecret"] = Convert.ToBase64String(Encoding.UTF8.GetBytes("browser-test-only-signing-key-32-bytes")),
                ["JwtOptions:Issuer"] = "browser-tests",
                ["JwtOptions:Audience"] = "browser-tests",
                ["APPLICATIONINSIGHTS_CONNECTION_STRING"] = "",
                ["AzureMonitor:ConnectionString"] = ""
            }));
            host.ConfigureServices(services => services.Configure<CorsOptions>(options =>
                options.AddPolicy("AllowSpecificOrigins", policy => policy
                    .WithOrigins(WebAddress.GetLeftPart(UriPartial.Authority))
                    .AllowAnyHeader().AllowAnyMethod().AllowCredentials()
                    .WithExposedHeaders("X-Total-Count", "X-Page-Number", "X-Page-Size", "X-Total-Pages",
                        "X-Paid-Total-Count", "X-Paid-Page-Number", "X-Paid-Page-Size", "X-Paid-Total-Pages",
                        "X-Unpaid-Total-Count", "X-Unpaid-Page-Number", "X-Unpaid-Page-Size", "X-Unpaid-Total-Pages"))));
        });
        api.UseKestrel(options => options.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps()));
        api.StartServer();
        ApiAddress = Address(api.Services);
    }

    private static Uri Address(IServiceProvider services)
    {
        var addresses = services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()?.Addresses;
        return new Uri(addresses?.Single() ?? throw new InvalidOperationException("Test server did not bind an address."));
    }

    private AppDbContext CreateDatabaseContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options);

    private static Member CreateMember(Guid id, string firstName, string lastName, string email, bool isAdmin) => new()
    {
        Id = id, Title = "Mr", FirstName = firstName, LastName = lastName, Email = email,
        Telephone = "07000000000", Address = "Test address", City = "Test city", Postcode = "TE1 1ST",
        NextOfKin = "Test contact", NextOfKinContact = "07000000001", Relationship = "Family",
        MembershipDate = new DateTime(2025, 1, 1), IsActive = true, IsAdmin = isAdmin
    };

    private void SetEnvironment(string key, string value)
    {
        originalEnvironment.Add(key, Environment.GetEnvironmentVariable(key));
        Environment.SetEnvironmentVariable(key, value);
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            if (File.Exists(Path.Combine(directory.FullName, "TogoleseSolidaritySystem.sln")))
                return directory.FullName;
        throw new InvalidOperationException("Could not locate the solution root.");
    }

    public async ValueTask DisposeAsync()
    {
        var errors = new List<Exception>();
        if (api is not null)
        {
            try { await api.DisposeAsync(); }
            catch (Exception error) { errors.Add(error); }
        }
        if (frontend is not null)
        {
            try { await frontend.DisposeAsync(); }
            catch (Exception error) { errors.Add(error); }
        }
        foreach (var (key, value) in originalEnvironment)
        {
            try { Environment.SetEnvironmentVariable(key, value); }
            catch (Exception error) { errors.Add(error); }
        }
        if (mayDeleteDatabase)
        {
            try
            {
                await using var db = CreateDatabaseContext();
                await db.Database.EnsureDeletedAsync();
            }
            catch (Exception error) { errors.Add(error); }
        }
        if (errors.Count > 0)
            throw new AggregateException("Browser test cleanup failed.", errors);
    }
}
