using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Infrastructure.Database;
using Xunit;
using Xunit.Abstractions;

namespace TogoleseSolidarity.API.Integration.Tests
{
    [Trait("Category", "Integration")]
    [Collection("Administrator environment")]
    public class MemberControllerTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
    {
        private readonly WebApplicationFactory<Program> _factory;
        private readonly ITestOutputHelper _output;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly Dictionary<string, string?> _originalEnvironment = new[]
        {
            "ConnectionStrings__WebConnectionString", "JwtOptions__SigningkeySecret", "JwtOptions__Issuer", "JwtOptions__Audience"
        }.ToDictionary(key => key, Environment.GetEnvironmentVariable);

        public MemberControllerTests(WebApplicationFactory<Program> factory, ITestOutputHelper output)
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__WebConnectionString", "Server=unused;Database=unused;");
            Environment.SetEnvironmentVariable("JwtOptions__SigningkeySecret",
                Convert.ToBase64String(Encoding.UTF8.GetBytes("test-only-signing-key-with-at-least-32-bytes")));
            Environment.SetEnvironmentVariable("JwtOptions__Issuer", "integration-tests");
            Environment.SetEnvironmentVariable("JwtOptions__Audience", "integration-tests");
            _factory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
            _output = output;
            _jsonOptions = new JsonSerializerOptions
            {
                ReferenceHandler = ReferenceHandler.Preserve,
                PropertyNameCaseInsensitive = true
            };
        }

        public void Dispose()
        {
            _factory.Dispose();
            foreach (var item in _originalEnvironment)
                Environment.SetEnvironmentVariable(item.Key, item.Value);
        }

        [Fact]
        public async Task UpdateContributionStatus_ThenGetCampaignMembers_ShouldReflectChange()
        {
            // Arrange
            WebApplicationFactory<Program> customFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove existing DbContext registration
                    ServiceDescriptor? dbContextDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                    if (dbContextDescriptor != null)
                    {
                        services.Remove(dbContextDescriptor);
                    }

                    ServiceDescriptor? dbContextServiceDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(AppDbContext));

                    if (dbContextServiceDescriptor != null)
                    {
                        services.Remove(dbContextServiceDescriptor);
                    }

                    // Add in-memory database with unique name
                    string databaseName = "TestDb_" + Guid.NewGuid();
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(databaseName);
                        options.EnableSensitiveDataLogging();
                    });

                    // Add fake authentication with default scheme
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });

                    services.AddAuthorization(options =>
                    {
                        options.AddPolicy("AdminPrivilege", policy => policy.RequireAuthenticatedUser());
                    });

                    // Build service provider to seed database
                    ServiceProvider sp = services.BuildServiceProvider();

                    using (IServiceScope scope = sp.CreateScope())
                    {
                        IServiceProvider scopedServices = scope.ServiceProvider;
                        AppDbContext db = scopedServices.GetRequiredService<AppDbContext>();

                        // Ensure database is created
                        db.Database.EnsureCreated();

                        // Clear any seed data from AppDbContext.OnModelCreating
                        db.Members.RemoveRange(db.Members);
                        db.Campaigns.RemoveRange(db.Campaigns);
                        db.Contributions.RemoveRange(db.Contributions);
                        db.SaveChanges();

                        // Seed test data
                        SeedTestDataAsync(db).Wait();

                        // This member joined after the campaign began and must not be assigned an unpaid amount.
                        db.Members.Add(new Member
                        {
                            Id = Guid.NewGuid(),
                            FirstName = "New",
                            LastName = "Joiner",
                            Email = "new.joiner@test.com",
                            IsActive = true,
                            MembershipDate = DateTime.Today
                        });
                        db.UnpaidContributionLogs.Add(new UnpaidContributionLog
                        {
                            Id = Guid.NewGuid(),
                            MemberId = TestData.MemberId,
                            CampaignId = TestData.CampaignId,
                            LoggedAt = DateTime.UtcNow
                        });
                        db.SaveChanges();
                    }
                });
            });

            HttpClient client = customFactory.CreateClient();

            Guid campaignId = TestData.CampaignId;
            Guid memberId = TestData.MemberId;
            Guid contributionId = TestData.ContributionId;

            _output.WriteLine($"🔵 TEST START: Campaign={campaignId}, Member={memberId}, Contribution={contributionId}");

            // Act 1: Get initial state
            _output.WriteLine("📊 Step 1: Getting initial campaign members");
            HttpResponseMessage initialResponse = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=false");

            string responseContent = await initialResponse.Content.ReadAsStringAsync();
            _output.WriteLine($"Raw Response: {responseContent}");

            CampaignMembersResponse? initialData = await initialResponse.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            _output.WriteLine($"Initial - Paid: {initialData?.PaidMembers?.Count() ?? 0}, Unpaid: {initialData?.UnpaidMembers?.Count() ?? 0}");
            Assert.NotNull(initialData);
            Assert.Empty(initialData.PaidMembers ?? []);
            Assert.Single(initialData.UnpaidMembers ?? []);
            Assert.Equal(memberId, initialData.UnpaidMembers!.Single().Id);

            // The closed-campaign history must apply the same join-date eligibility rule.
            HttpResponseMessage unpaidHistoryResponse = await client.GetAsync("/api/v1/campaigns/unpaid-grouped");
            List<UnpaidMembersGroupedByCampaignResponse>? unpaidHistory =
                await unpaidHistoryResponse.Content.ReadFromJsonAsync<List<UnpaidMembersGroupedByCampaignResponse>>(_jsonOptions);
            Assert.NotNull(unpaidHistory);
            Assert.Single(unpaidHistory);
            Assert.Equal(memberId, Assert.Single(unpaidHistory[0].Members).Id);

            // Act 2: Update contribution to Paid
            _output.WriteLine("💰 Step 2: Updating contribution status to PAID");
            UpdateUnpaidMemberContributionStatusDto updateDto = new UpdateUnpaidMemberContributionStatusDto
            {
                ContributionId = contributionId,
                MemberId = memberId,
                CampaignId = campaignId,
                PaymentStatus = PaymentStatus.Paid,
                Amount = 1500,
                Currency = "GBP",
                DateOfContribution = DateTime.Today
            };

            HttpResponseMessage updateResponse = await client.PatchAsJsonAsync("/api/v1/members/update-status", updateDto);
            _output.WriteLine($"Update response: {updateResponse.StatusCode}");
            if (!updateResponse.IsSuccessStatusCode)
            {
                string errorContent = await updateResponse.Content.ReadAsStringAsync();
                _output.WriteLine($"Error content: {errorContent}");
            }
            Assert.True(updateResponse.IsSuccessStatusCode, "Update should succeed");

            // Verify database state
            using (IServiceScope scope = customFactory.Services.CreateScope())
            {
                AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Contribution? dbContribution = await context.Contributions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == contributionId);

                _output.WriteLine($"🔍 DB Check - Contribution Status: {dbContribution?.PaymentStatus}, Amount: {dbContribution?.Amount}");
                Assert.NotNull(dbContribution);
                Assert.Equal(PaymentStatus.Paid, dbContribution.PaymentStatus);
            }

            // Act 3: Get updated state WITHOUT cache bypass
            _output.WriteLine("📊 Step 3: Getting campaign members WITHOUT cache bypass");
            HttpResponseMessage withoutBypassResponse = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=false");
            CampaignMembersResponse? withoutBypassData = await withoutBypassResponse.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            _output.WriteLine($"Without Bypass - Paid: {withoutBypassData?.PaidMembers?.Count() ?? 0}, Unpaid: {withoutBypassData?.UnpaidMembers?.Count() ?? 0}");

            // Act 4: Get updated state WITH cache bypass
            _output.WriteLine("📊 Step 4: Getting campaign members WITH cache bypass");
            HttpResponseMessage withBypassResponse = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=true");
            CampaignMembersResponse? withBypassData = await withBypassResponse.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            _output.WriteLine($"With Bypass - Paid: {withBypassData?.PaidMembers?.Count() ?? 0}, Unpaid: {withBypassData?.UnpaidMembers?.Count() ?? 0}");

            // Assert
            _output.WriteLine("✅ Assertions:");
            Assert.NotNull(withBypassData);

            int paidCount = withBypassData.PaidMembers?.Count() ?? 0;
            int unpaidCount = withBypassData.UnpaidMembers?.Count() ?? 0;

            _output.WriteLine($"   Expected: Paid=1, Unpaid=0");
            _output.WriteLine($"   Actual: Paid={paidCount}, Unpaid={unpaidCount}");

            Assert.Single(withBypassData.PaidMembers ?? []);
            Assert.Empty(withBypassData.UnpaidMembers ?? []);
            Assert.Equal(1500, withBypassData.TotalAmount);

            _output.WriteLine("🎉 TEST PASSED!");
        }

        [Fact]
        public async Task GetCampaignMembers_WithPaidMember_ShouldReturnCorrectAmountInPounds()
        {
            // Arrange
            WebApplicationFactory<Program> customFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove existing DbContext registration
                    ServiceDescriptor? dbContextDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                    if (dbContextDescriptor != null)
                    {
                        services.Remove(dbContextDescriptor);
                    }

                    ServiceDescriptor? dbContextServiceDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(AppDbContext));

                    if (dbContextServiceDescriptor != null)
                    {
                        services.Remove(dbContextServiceDescriptor);
                    }

                    // Add in-memory database with unique name
                    string databaseName = "TestDb_" + Guid.NewGuid();
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(databaseName);
                        options.EnableSensitiveDataLogging();
                    });

                    // Add fake authentication with default scheme
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });

                    services.AddAuthorization(options =>
                    {
                        options.AddPolicy("AdminPrivilege", policy => policy.RequireAuthenticatedUser());
                    });

                    // Build service provider to seed database
                    ServiceProvider sp = services.BuildServiceProvider();

                    using (IServiceScope scope = sp.CreateScope())
                    {
                        IServiceProvider scopedServices = scope.ServiceProvider;
                        AppDbContext db = scopedServices.GetRequiredService<AppDbContext>();

                        // Ensure database is created
                        db.Database.EnsureCreated();

                        // Clear any seed data from AppDbContext.OnModelCreating
                        db.Members.RemoveRange(db.Members);
                        db.Campaigns.RemoveRange(db.Campaigns);
                        db.Contributions.RemoveRange(db.Contributions);
                        db.SaveChanges();

                        // Seed test data with paid contribution
                        Campaign campaign = new Campaign
                        {
                            Id = TestData.CampaignId,
                            CampaignName = "Test Campaign",
                            Amount = 15m, // £15 in pounds
                            StartDate = DateTime.Today.AddDays(-7),
                            Status = Status.Opened,
                            ClaimType = ClaimType.Disability,
                            Description = "Test"
                        };

                        Member member = new Member
                        {
                            Id = TestData.MemberId,
                            FirstName = "John",
                            LastName = "Doe",
                            Email = "john@test.com",
                            Telephone = "1234567890",
                            IsActive = true,
                            IsEligibleToClaim = true,
                            MembershipDate = DateTime.Today,
                            Memberships = []
                        };

                        Contribution contribution = new Contribution
                        {
                            Id = TestData.ContributionId,
                            MemberId = TestData.MemberId,
                            CampaignId = TestData.CampaignId,
                            Amount = 1500, // £15.00 in pence (1500 pence = £15)
                            PaymentStatus = PaymentStatus.Paid,
                            Currency = "GBP",
                            DateOfContribution = DateTime.Today
                        };

                        db.Campaigns.Add(campaign);
                        db.Members.Add(member);
                        db.Contributions.Add(contribution);
                        db.SaveChanges();
                    }
                });
            });

            HttpClient client = customFactory.CreateClient();
            Guid campaignId = TestData.CampaignId;

            _output.WriteLine($"🔵 TEST START: Verifying amount accuracy for campaign {campaignId}");
            _output.WriteLine($"💷 Campaign Amount: £15 (stored as 15m decimal)");
            _output.WriteLine($"💷 Contribution Amount: 1500 pence (should display as £15.00)");

            // Act
            HttpResponseMessage response = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=true");

            string responseContent = await response.Content.ReadAsStringAsync();
            _output.WriteLine($"Response: {responseContent}");

            CampaignMembersResponse? data = await response.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            // Assert
            Assert.NotNull(data);
            Assert.Single(data.PaidMembers ?? []);
            Assert.Empty(data.UnpaidMembers ?? []);

            // Verify total amount is in pence (1500 = £15.00)
            _output.WriteLine($"✅ Total Amount: {data.TotalAmount} pence");
            Assert.Equal(1500, data.TotalAmount);

            // Verify individual member's contribution amount
            MemberRead? paidMember = data.PaidMembers?.FirstOrDefault();
            Assert.NotNull(paidMember);
            Assert.NotNull(paidMember.Memberships);
            Assert.Single(paidMember.Memberships);

            ContributionReadDto? contribution = paidMember.Memberships.FirstOrDefault();
            Assert.NotNull(contribution);

            _output.WriteLine($"✅ Member Contribution Amount: {contribution.Amount} pence (£{contribution.Amount / 100m:F2})");
            Assert.Equal(1500, contribution.Amount);

            // Verify the amount converts correctly to pounds
            decimal amountInPounds = contribution.Amount / 100m;
            _output.WriteLine($"✅ Verified: {contribution.Amount} pence = £{amountInPounds:F2}");
            Assert.Equal(15m, amountInPounds);

            _output.WriteLine("🎉 TEST PASSED - Amounts are accurate!");
        }

        [Fact]
        public async Task GetCampaignMembers_WithMultiplePaidMembers_ShouldReturnCorrectTotalAmount()
        {
            // Arrange
            WebApplicationFactory<Program> customFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove existing DbContext registration
                    ServiceDescriptor? dbContextDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                    if (dbContextDescriptor != null)
                    {
                        services.Remove(dbContextDescriptor);
                    }

                    ServiceDescriptor? dbContextServiceDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(AppDbContext));

                    if (dbContextServiceDescriptor != null)
                    {
                        services.Remove(dbContextServiceDescriptor);
                    }

                    // Add in-memory database with unique name
                    string databaseName = "TestDb_" + Guid.NewGuid();
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(databaseName);
                        options.EnableSensitiveDataLogging();
                    });

                    // Add fake authentication with default scheme
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });

                    services.AddAuthorization(options =>
                    {
                        options.AddPolicy("AdminPrivilege", policy => policy.RequireAuthenticatedUser());
                    });

                    // Build service provider to seed database
                    ServiceProvider sp = services.BuildServiceProvider();

                    using (IServiceScope scope = sp.CreateScope())
                    {
                        IServiceProvider scopedServices = scope.ServiceProvider;
                        AppDbContext db = scopedServices.GetRequiredService<AppDbContext>();

                        // Ensure database is created
                        db.Database.EnsureCreated();

                        // Clear any seed data from AppDbContext.OnModelCreating
                        db.Members.RemoveRange(db.Members);
                        db.Campaigns.RemoveRange(db.Campaigns);
                        db.Contributions.RemoveRange(db.Contributions);
                        db.SaveChanges();

                        // Seed test data with multiple paid contributions
                        Campaign campaign = new Campaign
                        {
                            Id = TestData.CampaignId,
                            CampaignName = "Test Campaign",
                            Amount = 15m, // £15 in pounds
                            StartDate = DateTime.Today.AddDays(-7),
                            Status = Status.Opened,
                            ClaimType = ClaimType.Disability,
                            Description = "Test"
                        };

                        Member member1 = new Member
                        {
                            Id = TestData.MemberId,
                            FirstName = "John",
                            LastName = "Doe",
                            Email = "john@test.com",
                            Telephone = "1234567890",
                            IsActive = true,
                            IsEligibleToClaim = true,
                            MembershipDate = DateTime.Today,
                            Memberships = []
                        };

                        Member member2 = new Member
                        {
                            Id = Guid.NewGuid(),
                            FirstName = "Jane",
                            LastName = "Smith",
                            Email = "jane@test.com",
                            Telephone = "0987654321",
                            IsActive = true,
                            IsEligibleToClaim = true,
                            MembershipDate = DateTime.Today,
                            Memberships = []
                        };

                        Member member3 = new Member
                        {
                            Id = Guid.NewGuid(),
                            FirstName = "Bob",
                            LastName = "Johnson",
                            Email = "bob@test.com",
                            Telephone = "5555555555",
                            IsActive = true,
                            IsEligibleToClaim = true,
                            MembershipDate = DateTime.Today,
                            Memberships = []
                        };

                        // Different amounts to test: £15.00, £20.50, £7.25
                        Contribution contribution1 = new Contribution
                        {
                            Id = TestData.ContributionId,
                            MemberId = member1.Id,
                            CampaignId = TestData.CampaignId,
                            Amount = 1500, // £15.00 in pence
                            PaymentStatus = PaymentStatus.Paid,
                            Currency = "GBP",
                            DateOfContribution = DateTime.Today
                        };

                        Contribution contribution2 = new Contribution
                        {
                            Id = Guid.NewGuid(),
                            MemberId = member2.Id,
                            CampaignId = TestData.CampaignId,
                            Amount = 2050, // £20.50 in pence
                            PaymentStatus = PaymentStatus.Paid,
                            Currency = "GBP",
                            DateOfContribution = DateTime.Today
                        };

                        Contribution contribution3 = new Contribution
                        {
                            Id = Guid.NewGuid(),
                            MemberId = member3.Id,
                            CampaignId = TestData.CampaignId,
                            Amount = 725, // £7.25 in pence
                            PaymentStatus = PaymentStatus.Paid,
                            Currency = "GBP",
                            DateOfContribution = DateTime.Today
                        };

                        db.Campaigns.Add(campaign);
                        db.Members.Add(member1);
                        db.Members.Add(member2);
                        db.Members.Add(member3);
                        db.Contributions.Add(contribution1);
                        db.Contributions.Add(contribution2);
                        db.Contributions.Add(contribution3);
                        db.SaveChanges();
                    }
                });
            });

            HttpClient client = customFactory.CreateClient();
            Guid campaignId = TestData.CampaignId;

            _output.WriteLine($"🔵 TEST START: Verifying total amount calculation");
            _output.WriteLine($"💷 Member 1: 1500 pence = £15.00");
            _output.WriteLine($"💷 Member 2: 2050 pence = £20.50");
            _output.WriteLine($"💷 Member 3: 725 pence = £7.25");
            _output.WriteLine($"💷 Expected Total: 4275 pence = £42.75");

            // Act
            HttpResponseMessage response = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=true");

            CampaignMembersResponse? data = await response.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            // Assert
            Assert.NotNull(data);
            Assert.Equal(3, data.PaidMembers?.Count() ?? 0);
            Assert.Empty(data.UnpaidMembers ?? []);

            // Verify total amount is the sum in pence
            long expectedTotal = 1500 + 2050 + 725; // = 4275 pence = £42.75
            _output.WriteLine($"✅ Total Amount: {data.TotalAmount} pence");
            Assert.Equal(expectedTotal, data.TotalAmount);

            // Verify the total converts correctly to pounds
            decimal totalInPounds = data.TotalAmount / 100m;
            _output.WriteLine($"✅ Verified: {data.TotalAmount} pence = £{totalInPounds:F2}");
            Assert.Equal(42.75m, totalInPounds);

            // Verify each individual member's contribution amount
            List<MemberRead>? paidMembers = data.PaidMembers?.ToList();
            Assert.NotNull(paidMembers);

            foreach (var member in paidMembers)
            {
                var contribution = member.Memberships?.FirstOrDefault();
                Assert.NotNull(contribution);
                decimal amountInPounds = contribution.Amount / 100m;
                _output.WriteLine($"   Member {member.FirstName}: {contribution.Amount} pence = £{amountInPounds:F2}");
            }

            _output.WriteLine("🎉 TEST PASSED - Total amount calculation is accurate!");
        }

        [Fact]
        public async Task UpdateExistingContribution_ShouldUpdateAmountCorrectly()
        {
            // Arrange
            WebApplicationFactory<Program> customFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Remove existing DbContext registration
                    ServiceDescriptor? dbContextDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));

                    if (dbContextDescriptor != null)
                    {
                        services.Remove(dbContextDescriptor);
                    }

                    ServiceDescriptor? dbContextServiceDescriptor = services.SingleOrDefault(
                        d => d.ServiceType == typeof(AppDbContext));

                    if (dbContextServiceDescriptor != null)
                    {
                        services.Remove(dbContextServiceDescriptor);
                    }

                    // Add in-memory database with unique name
                    string databaseName = "TestDb_" + Guid.NewGuid();
                    services.AddDbContext<AppDbContext>(options =>
                    {
                        options.UseInMemoryDatabase(databaseName);
                        options.EnableSensitiveDataLogging();
                    });

                    // Add fake authentication with default scheme
                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = "Test";
                        options.DefaultChallengeScheme = "Test";
                    })
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });

                    services.AddAuthorization(options =>
                    {
                        options.AddPolicy("AdminPrivilege", policy => policy.RequireAuthenticatedUser());
                    });

                    // Build service provider to seed database
                    ServiceProvider sp = services.BuildServiceProvider();

                    using (IServiceScope scope = sp.CreateScope())
                    {
                        IServiceProvider scopedServices = scope.ServiceProvider;
                        AppDbContext db = scopedServices.GetRequiredService<AppDbContext>();

                        // Ensure database is created
                        db.Database.EnsureCreated();

                        // Clear any seed data from AppDbContext.OnModelCreating
                        db.Members.RemoveRange(db.Members);
                        db.Campaigns.RemoveRange(db.Campaigns);
                        db.Contributions.RemoveRange(db.Contributions);
                        db.SaveChanges();

                        // Seed test data with EXISTING unpaid contribution with wrong amount (campaign amount in pounds)
                        Campaign campaign = new Campaign
                        {
                            Id = TestData.CampaignId,
                            CampaignName = "Test Campaign",
                            Amount = 15m, // £15 in pounds
                            StartDate = DateTime.Today.AddDays(-7),
                            Status = Status.Opened,
                            ClaimType = ClaimType.Disability,
                            Description = "Test"
                        };

                        Member member = new Member
                        {
                            Id = TestData.MemberId,
                            FirstName = "John",
                            LastName = "Doe",
                            Email = "john@test.com",
                            Telephone = "1234567890",
                            IsActive = true,
                            IsEligibleToClaim = true,
                            MembershipDate = DateTime.Today,
                            Memberships = []
                        };

                        // Create contribution with WRONG amount (15 instead of 1500)
                        // This simulates existing data that has campaign amount in pounds
                        Contribution contribution = new Contribution
                        {
                            Id = TestData.ContributionId,
                            MemberId = TestData.MemberId,
                            CampaignId = TestData.CampaignId,
                            Amount = 15, // ❌ Wrong: campaign amount in pounds instead of pence
                            PaymentStatus = PaymentStatus.Unpaid,
                            Currency = "GBP",
                            DateOfContribution = DateTime.Today.AddDays(-1)
                        };

                        db.Campaigns.Add(campaign);
                        db.Members.Add(member);
                        db.Contributions.Add(contribution);
                        db.SaveChanges();
                    }
                });
            });

            HttpClient client = customFactory.CreateClient();
            Guid campaignId = TestData.CampaignId;
            Guid memberId = TestData.MemberId;
            Guid contributionId = TestData.ContributionId;

            _output.WriteLine($"🔵 TEST START: Verifying amount update on existing contribution");
            _output.WriteLine($"💷 Existing Amount (WRONG): 15 pence (campaign amount in pounds)");
            _output.WriteLine($"💷 Update Amount (CORRECT): 1500 pence (£15.00)");

            // Act: Update the existing contribution with correct amount
            UpdateUnpaidMemberContributionStatusDto updateDto = new UpdateUnpaidMemberContributionStatusDto
            {
                ContributionId = contributionId,
                MemberId = memberId,
                CampaignId = campaignId,
                PaymentStatus = PaymentStatus.Paid,
                Amount = 1500, // Correct amount in pence
                Currency = "GBP",
                DateOfContribution = DateTime.Today
            };

            HttpResponseMessage updateResponse = await client.PatchAsJsonAsync("/api/v1/members/update-status", updateDto);

            string errorContent = "";
            if (!updateResponse.IsSuccessStatusCode)
            {
                errorContent = await updateResponse.Content.ReadAsStringAsync();
                _output.WriteLine($"❌ Error content: {errorContent}");
            }
            Assert.True(updateResponse.IsSuccessStatusCode, $"Update should succeed. Error: {errorContent}");

            // Verify the contribution was updated with correct amount
            using (IServiceScope scope = customFactory.Services.CreateScope())
            {
                AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Contribution? dbContribution = await context.Contributions
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.Id == contributionId);

                _output.WriteLine($"🔍 DB Check - Status: {dbContribution?.PaymentStatus}, Amount: {dbContribution?.Amount}");
                Assert.NotNull(dbContribution);
                Assert.Equal(PaymentStatus.Paid, dbContribution.PaymentStatus);
                Assert.Equal(1500, dbContribution.Amount); // ✅ Should be 1500, not 15
            }

            // Verify the API returns correct total
            HttpResponseMessage response = await client.GetAsync(
                $"/api/v1/members/campaigns/{campaignId}/paid-unpaid-members?bypassCache=true");

            CampaignMembersResponse? data = await response.Content.ReadFromJsonAsync<CampaignMembersResponse>(_jsonOptions);

            Assert.NotNull(data);
            Assert.Single(data.PaidMembers ?? []);
            Assert.Empty(data.UnpaidMembers ?? []);

            _output.WriteLine($"✅ Total Amount: {data.TotalAmount} pence (£{data.TotalAmount / 100m:F2})");
            Assert.Equal(1500, data.TotalAmount); // ✅ Should be 1500, not 15

            _output.WriteLine("🎉 TEST PASSED - Existing contribution amount updated correctly!");
        }

        private static async Task SeedTestDataAsync(AppDbContext context)
        {
            // Ensure the database schema is created
            await context.Database.EnsureCreatedAsync();

            // Clear any existing seed data that conflicts with our test data
            Member? existingMember = await context.Members.FindAsync(TestData.MemberId);
            if (existingMember != null)
            {
                context.Members.Remove(existingMember);
            }

            Campaign campaign = new Campaign
            {
                Id = TestData.CampaignId,
                CampaignName = "Test Campaign",
                Amount = 15m,
                StartDate = DateTime.Today.AddDays(-7),
                Status = Status.Closed,
                ClaimType = ClaimType.Disability,
                Description = "Test"
            };

            Member member = new Member
            {
                Id = TestData.MemberId,
                FirstName = "John",
                LastName = "Doe",
                Email = "john@test.com",
                Telephone = "1234567890",
                IsActive = true,
                IsEligibleToClaim = true,
                MembershipDate = DateTime.Today.AddDays(-14),
                Memberships = []
            };

            Contribution contribution = new Contribution
            {
                Id = TestData.ContributionId,
                MemberId = TestData.MemberId,
                CampaignId = TestData.CampaignId,
                Amount = 1500,
                PaymentStatus = PaymentStatus.Unpaid,
                Currency = "GBP",
                DateOfContribution = DateTime.Today.AddDays(-1)
            };

            context.Campaigns.Add(campaign);
            context.Members.Add(member);
            context.Contributions.Add(contribution);
            await context.SaveChangesAsync();
        }
    }

    // Fake authentication handler for testing
    public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger, UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            System.Security.Claims.Claim[] claims = new[] {
                new System.Security.Claims.Claim(ClaimTypes.Name, "Test user"),
                new System.Security.Claims.Claim(ClaimTypes.NameIdentifier, "test-id"),
                new System.Security.Claims.Claim(ClaimTypes.Role, "Admin")
            };
            ClaimsIdentity identity = new ClaimsIdentity(claims, "Test");
            ClaimsPrincipal principal = new ClaimsPrincipal(identity);
            AuthenticationTicket ticket = new AuthenticationTicket(principal, "Test");

            AuthenticateResult result = AuthenticateResult.Success(ticket);
            return Task.FromResult(result);
        }
    }

    public static class TestData
    {
        public static readonly Guid CampaignId = Guid.Parse("a50c0a15-330c-4d85-da2b-08de9c9636ca");
        public static readonly Guid MemberId = Guid.Parse("a1b2c3d4-e5f6-7890-abcd-ef1234567890"); // Changed to avoid conflict with seed data
        public static readonly Guid ContributionId = Guid.Parse("a45ce4a4-1bc8-41eb-c310-08deac4d6ca4");
    }
}
