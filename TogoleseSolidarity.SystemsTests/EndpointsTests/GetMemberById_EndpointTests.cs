//using FluentAssertions;
//using FluentAssertions.Execution;
//using Microsoft.AspNetCore.Authentication;
//using Microsoft.AspNetCore.Mvc.Testing;
//using Microsoft.AspNetCore.TestHost;
//using Newtonsoft.Json;
//using System.Net;
//using System.Net.Http.Headers;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.SystemsTests.Configurations.Routes;
//using TogoleseSolidarity.SystemsTests.Data;
//using TogoleseSolidarity.SystemsTests.Helpers;
//using Xunit.Abstractions;

//namespace TogoleseSolidarity.SystemsTests.EndpointsTests;

//public class GetMemberById_EndpointTests
//{
//    private readonly ITestOutputHelper _testOutputHelper;
//    private readonly ILogger _logger;
//    private readonly HttpClient _httpClient;
//    private List<Member> Members { get; set; } = new();

//    public GetMemberById_EndpointTests(ITestOutputHelper testOutputHelper)
//    {
//        _testOutputHelper = testOutputHelper;
//        Members = SeedData.Members();
//        //_logger = XUnitLogger.(_testOutputHelper);
//        var factory = new WebApiApplication(_testOutputHelper);
//        var clientOptions = new WebApplicationFactoryClientOptions { AllowAutoRedirect = false };
//        _httpClient = factory.WithWebHostBuilder(builder =>
//        {
//            builder.ConfigureTestServices(services =>
//            {
//                services.AddAuthentication("TestScheme")
//                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
//                            "TestScheme", options => { });
//            });
//        }).CreateClient(clientOptions);
//    }

//    [Fact]
//    public async Task GetMemberById_WhenCalledWithGivenId_Return200OkStatusCode()
//    {
//        var member = Members.FirstOrDefault();
//        var requestUri = Routes.Members.GetMemberById(member.Id);
//        var result = await _httpClient.GetAsync(requestUri);
//        result.StatusCode.Should().Be(HttpStatusCode.OK);
//    }

//    [Fact]
//    public async Task GetMemberById_WhenCalledWithGivenId_ReturnsSeededMembers()
//    {
//        var member = Members.FirstOrDefault();
//        if (member == null)
//            throw new InvalidOperationException("No seeded members available for test.");

//        var requestUri = Routes.Members.GetMemberById(member.Id);

//        var result = await GetAndDeserialize(requestUri);

//        using var _ = new AssertionScope();

//        result.Should().NotBeNull();
//        result!.Id.Should().Be(member.Id);
//        result.FirstName.Should().Be(member.FirstName);
//        result.Should().BeEquivalentTo(member, options =>
//            options.Excluding(m => m.Memberships)
//                   .Excluding(m => m.Claims));
//    }

//    [Fact]
//    public async Task GetMemberById_WhenCalledWithNonExistentMemberId_Returns404StatusCode()
//    {
//        var nonExistentMemberId = Guid.NewGuid();
//        var requestUri = Routes.Members.GetMemberById(nonExistentMemberId);
//        var response = await _httpClient.GetAsync(requestUri);
//        using var _ = new AssertionScope();
//        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
//    }

//    [Fact]
//    public async Task GetMemberById_WhenCalledWithNoAuthorizationHeader_Returns401StatusCode()
//    {
//        _httpClient.DefaultRequestHeaders.Add("X-Test-Unauthorized", "true");
//        var member = Members.FirstOrDefault();
//        if (member == null)
//            throw new InvalidOperationException("No seeded members available for test.");

//        var requestUri = Routes.Members.GetMemberById(member.Id);
//        var response = await _httpClient.GetAsync(requestUri);
//        using var _ = new AssertionScope();
//        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
//    }

//    [Fact]
//    public async Task GetMemberById_WhenCalledWithUserLacksPermissions_Returns403StatusCode()
//    {
//        _httpClient.DefaultRequestHeaders.Add("X-Test-Forbidden", "true");
//        var member = Members.FirstOrDefault();
//        if (member == null)
//            throw new InvalidOperationException("No seeded members available for test.");
//        var requestUri = Routes.Members.GetMemberById(member.Id);
//        var response = await _httpClient.GetAsync(requestUri);
//        using var _ = new AssertionScope();
//        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
//    }

//    private async Task<Member?> GetAndDeserialize(string route)
//    {
//        var response = await _httpClient.GetAsync(route);

//        response.EnsureSuccessStatusCode();
//        var responseString = await response.Content.ReadAsStringAsync();
//        var member = JsonConvert.DeserializeObject<Member>(responseString);
//        return member;
//    }
//}
