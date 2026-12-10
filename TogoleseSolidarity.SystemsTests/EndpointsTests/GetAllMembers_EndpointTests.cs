//using FluentAssertions;
//using FluentAssertions.Execution;
//using Microsoft.AspNetCore.Authentication;
//using Microsoft.AspNetCore.Mvc.Testing;
//using Microsoft.AspNetCore.TestHost;
//using Newtonsoft.Json;
//using System.Net;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.SystemsTests.Configurations.Routes;
//using TogoleseSolidarity.SystemsTests.Data;
//using TogoleseSolidarity.SystemsTests.Helpers;
//using Xunit.Abstractions;

//namespace TogoleseSolidarity.SystemsTests.EndpointsTests
//{
//    public class GetAllMembers_EndpointTests
//    {
//        private readonly HttpClient _httpClient;
//        private ITestOutputHelper _testOutputHelper;
//        private readonly ILogger _logger;
//        private List<Member> Members { get; set; } = new();

//        public GetAllMembers_EndpointTests(ITestOutputHelper testOutputHelper)
//        {
//            _testOutputHelper = testOutputHelper;
//            Members = SeedData.Members();
//            //_logger = XUnitLogger.CreateLogger<Swagger>(_testOutputHelper);
//            var factory = new WebApiApplication(_testOutputHelper);
//            var clientOptions = new WebApplicationFactoryClientOptions { AllowAutoRedirect = false };
//            _httpClient = factory.WithWebHostBuilder(builder =>
//            {
//                builder.ConfigureTestServices(services =>
//                {
//                    services.AddAuthentication("TestScheme")
//                            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
//                                "TestScheme", options => { });

//                    services.AddAuthorization(options =>
//                    {
//                        options.AddPolicy("AdminPolicy", policy =>
//                        {
//                            policy.RequireAuthenticatedUser();
//                            policy.RequireRole("Admin");
//                        });
//                    });
//                });
//            }).CreateClient(clientOptions);
//        }

//        [Fact]
//        public async Task GetAllMembersAsync_WhenCalled_Return200OkStatusCode()
//        {
//            var member = Members.FirstOrDefault();
//            var requestUri = Routes.Members.GetMembers(1,3);
//            var result = await _httpClient.GetAsync(requestUri);
//            result.StatusCode.Should().Be(HttpStatusCode.OK);
//        }

//        [Fact]
//        public async Task GetAllMembersAsync_WhenAuthorizedUserCalled_ReturnsAllSeededMembers()
//        {
//            var requestUri = Routes.Members.GetMembers(1, 3);

//            var result = await GetAndDeserialize(requestUri);

//            using var _ = new AssertionScope();
//            result.Should().NotBeNull();
//            result!.Count.Should().Be(Members.Count);
//            result.Should().BeEquivalentTo(Members, options =>
//                options.Excluding(m => m.Memberships)
//                       .Excluding(m => m.Claims));
//        }

//        [Fact]
//        public async Task GetAllMembersAsync_WhenAuthorizedUserCalledWithFilter_ReturnsFilteredMembers()
//        {
//            var filter = "Doe";
//            var requestUri = Routes.Members.GetMembers(1, 10, filter);
//            var result = await GetAndDeserialize(requestUri);
            
//            using var _ = new AssertionScope();
//            result.Should().NotBeNull();
//            result.Count.Should().Be(1);
//            result.First().FirstName.Should().Be("John");
//        }

//        [Fact]
//        public async Task GetAllMembersAsync_WhenUnauthorizedUserCalled_Returns403StatusCode()
//        {
//            var requestUri = Routes.Members.GetMembers(1, 10);

//            _httpClient.DefaultRequestHeaders.Add("X-Test-Unauthorized", "true");

//            var response = await _httpClient.GetAsync(requestUri);

//            using var _ = new AssertionScope();
//            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
//        }

//        private async Task<List<Member>?> GetAndDeserialize(string route)
//        {
//            var response = await _httpClient.GetAsync(route);

//            response.EnsureSuccessStatusCode();
//            var responseString = await response.Content.ReadAsStringAsync();
//            var members = JsonConvert.DeserializeObject<List<Member>>(responseString);

//            return members;
//        }
//    }
//}