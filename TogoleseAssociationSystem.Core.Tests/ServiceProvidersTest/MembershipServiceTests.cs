//using FluentAssertions;
//using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
//using Microsoft.Extensions.Logging;
//using Moq;
//using Moq.Protected;
//using Newtonsoft.Json;
//using System;
//using System.Collections.Generic;
//using System.Net;
//using System.Net.Http;
//using System.Threading;
//using System.Threading.Tasks;
//using TogoleseSolidarity.Core.DTOs;
//using TogoleseSolidarity.Core.ServiceProvider;
//using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
//using Xunit;

//namespace TogoleseSolidarity.Core.Tests.ServiceProvidersTest;

//public class MembershipServiceTests
//{
//    //private readonly Mock<HttpClient> mockHttpClient;
//    private readonly HttpClient mockHttpClient;
//    private readonly Mock<IAlertService> mockAlertService;
//    private readonly Mock<IAccessTokenProvider> mockAccessTokenProvider;
//    private readonly MembershipService memberService;
//    private Mock<HttpMessageHandler> httpMessageHandler;

//    public MembershipServiceTests()
//    {
//        //mockHttpClient = new Mock<HttpClient>();
//        httpMessageHandler = new Mock<HttpMessageHandler>();

//        mockHttpClient = new HttpClient(httpMessageHandler.Object)
//        {
//            BaseAddress = new Uri("http://dummy.com")
//        };
//        mockAlertService = new Mock<IAlertService>();
//        mockAccessTokenProvider = new Mock<IAccessTokenProvider>();
//        mockAccessTokenProvider
//            .Setup(x => x.RequestAccessToken())
//            .ReturnsAsync(new AccessTokenResult(AccessTokenResultStatus.Success, new AccessToken { Value = "dummy-token" }, null, null));

//        memberService = new MembershipService(mockHttpClient, mockAlertService.Object, Mock.Of<ILogger<MembershipService>>(), mockAccessTokenProvider.Object);
//    }

//    //[Fact]
//    //public async Task CheckExistingMemberByNameAsync_ReturnsMemberId_WhenMemberExists()
//    //{
//    //    // Arrange
//    //    var memberId = Guid.NewGuid();
//    //    var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//    //    {
//    //        Content = new StringContent(JsonConvert.SerializeObject(memberId))
//    //    };
//    //    SetMessageHandler(responseMessage);

//    //    // Act
//    //    var result = await memberService.CheckExistingMemberByNameAsync("John", "Doe");

//    //    // Assert
//    //    result.Should().Be(memberId);
//    //}

//    [Fact]
//    public async Task CheckExistingMemberByNameAsync_ReturnsNull_WhenNoMemberFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CheckExistingMemberByNameAsync("Jane", "Smith");

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task CheckExistingMemberByNameAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CheckExistingMemberByNameAsync("Jane", "Smith");

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetMemberByIdAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        await memberService.GetMemberByIdAsync(Guid.NewGuid());
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetMemberByIdAsync_ShowsAlert_WhenNoMemberFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMemberByIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task GetMembersAsync_ReturnsEmpty_WhenNoMembersFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetMembersAsync_ReturnsEmpty_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task CreateMemberAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateMemberAsync(new MemberToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task CreateMemberAsync_ShowsAlert_WhenNoMemberFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateMemberAsync(new MemberToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateMembershipAsync(new MembershipContributionToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ShowsAlert_WhenNoMemberFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateMembershipAsync(new MembershipContributionToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateMemberDetails_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.UpdateMemberDetails(new MemberUpdateDto { Id = Guid.NewGuid() });

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateMemberDetails_ShowsAlert_WhenNoMemberFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.UpdateMemberDetails(new MemberUpdateDto { Id = Guid.NewGuid() });

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateMemberDetails_ShowsAlert_OnFailureResponse()
//    {
//        // Arrange
//        var failure = new { Detail = "Update failed" };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(failure))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.UpdateMemberDetails(new MemberUpdateDto { Id = Guid.NewGuid() });

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("500 Internal Server Error."), Times.Once);
//    }

//    [Fact]
//    public async Task GetAllExistingMembersAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllExistingMembersAsync();

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetAllExistingMembersAsync_ReturnsEmpty_WhenNoMembersFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllExistingMembersAsync();

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllMembershipsAsync();

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ShowsAlert_WhenNoMembershipsFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllMembershipsAsync();

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task CreateClaimAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateClaimAsync(new ClaimToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task CreateClaimAsync_ShowsAlert_WhenNoClaimFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateClaimAsync(new ClaimToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act & Assert
//        await memberService.GetClaimByIdAsync(Guid.NewGuid());
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ShowsAlert_WhenNoClaimFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimByIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateClaimAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        await memberService.UpdateClaimAsync(new ClaimToUpdate { Id = Guid.NewGuid() });

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ShowsAlert_OnBadRequest()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.BadRequest);
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimsByMemberIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("Bad request."), Times.Once);
//    }

//    [Fact]
//    public async Task GetMemberByIdAsync_ReturnsMember_WhenMemberExists()
//    {
//        // Arrange
//        var memberId = Guid.NewGuid();
//        var memberRead = new MemberRead { Id = memberId };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(memberRead))
//        };
//        SetMessageHandler(responseMessage);
//        //mockHttpClient.Setup(client => client.GetAsync(It.IsAny<string>())).ReturnsAsync(responseMessage);

//        // Act
//        var result = await memberService.GetMemberByIdAsync(memberId);

//        // Assert
//        Assert.NotNull(result);
//        Assert.Equal(memberId, result.Id);
//    }

//    [Fact]
//    public async Task CreateMemberAsync_ReturnsMember_WhenMemberIsCreated()
//    {
//        // Arrange
//        var memberToAdd = new MemberToAdd();
//        var memberRead = new MemberRead();
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(memberRead))
//        };

//        SetMessageHandler(responseMessage);
//        // Act
//        var result = await memberService.CreateMemberAsync(memberToAdd);

//        // Assert
//        result.Should().BeEquivalentTo(memberRead);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ReturnsMembership_WhenMembershipIsCreated()
//    {
//        // Arrange
//        var contributionToAdd = new MembershipContributionToAdd();
//        var membershipRead = new MembershipContributionReadDto();
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(membershipRead))
//        };

//        SetMessageHandler(responseMessage);
//        // Act
//        var result = await memberService.CreateMembershipAsync(contributionToAdd);

//        // Assert
//        result.Should().BeEquivalentTo(membershipRead);
//    }

//    [Fact]
//    public async Task UpdateMemberDetails_ReturnsUpdatedMember_WhenMemberIsUpdated()
//    {
//        // Arrange
//        var memberUpdate = new MemberUpdateDto { Id = Guid.NewGuid() };
//        var memberRead = new MemberRead();
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(memberRead))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.UpdateMemberDetails(memberUpdate);

//        // Assert
//        result.Should().BeEquivalentTo(memberRead);
//    }

//    [Fact]
//    public async Task GetAllExistingMembersAsync_ReturnsMembers_WhenMembersExist()
//    {
//        // Arrange
//        var members = new List<MemberRead> { new MemberRead() };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(members))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllExistingMembersAsync();

//        // Assert
//        result.Should().BeEquivalentTo(members);
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsMemberships_WhenMembershipsExist()
//    {
//        // Arrange
//        var memberships = new List<MembershipContributionReadDto> { new MembershipContributionReadDto() };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(memberships))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllMembershipsAsync();

//        // Assert
//        result.Should().BeEquivalentTo(memberships);
//    }

//    [Fact]
//    public async Task CreateClaimAsync_ReturnsClaim_WhenClaimIsCreated()
//    {
//        // Arrange
//        var claimToAdd = new ClaimToAdd();
//        var claimRead = new ClaimReadDto();
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(claimRead))
//        };

//        SetMessageHandler(responseMessage);
//        // Act
//        var result = await memberService.CreateClaimAsync(claimToAdd);

//        // Assert
//        result.Should().BeEquivalentTo(claimRead);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsClaim_WhenClaimExists()
//    {
//        // Arrange
//        var claimId = Guid.NewGuid();
//        var claimRead = new ClaimReadDto { Id = claimId };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(claimRead))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimByIdAsync(claimId);

//        // Assert
//        result.Should().BeEquivalentTo(claimRead);
//    }

//    [Fact]
//    public async Task UpdateClaimAsync_UpdatesClaim_WhenClaimIsUpdated()
//    {
//        // Arrange
//        var claimUpdate = new ClaimToUpdate { Id = Guid.Empty, Name = ("test") };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(new ClaimReadDto() { Id = Guid.Empty, Name = "new test" }))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        await memberService.UpdateClaimAsync(claimUpdate);

//        // Assert
//        mockAlertService.Verify(service => service.ShowAlert(It.IsAny<string>()), Times.Never);
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ReturnsClaims_WhenClaimsExist()
//    {
//        // Arrange
//        var memberId = Guid.NewGuid();
//        var claims = new List<ClaimReadDto> { new ClaimReadDto() };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(claims))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimsByMemberIdAsync(memberId);

//        // Assert
//        result.Should().BeEquivalentTo(claims);
//    }

//    [Fact]
//    public async Task GetMembersAsync_ReturnsMembers_WhenMembersExist()
//    {
//        // Arrange
//        var members = new List<MemberRead> { new MemberRead() };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(members))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEquivalentTo(members);
//    }

//    [Fact]
//    public async Task GetAllExistingMembersAsync_ReturnsEmpty_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllExistingMembersAsync();

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsEmpty_WhenResponseIsEmptyArray()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllMembershipsAsync();

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("No member found"), Times.Once);
//    }

//    [Fact]
//    public async Task CreateClaimAsync_ReturnsNull_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.CreateClaimAsync(new ClaimToAdd());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsNull_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimByIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeNull();
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task GetMembersAsync_SetsAuthorizationHeader_WhenTokenIsAvailable()
//    {
//        // Arrange
//        var members = new List<MemberRead> { new MemberRead() };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(members))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEquivalentTo(members);
//        mockHttpClient.DefaultRequestHeaders.Authorization.Should().NotBeNull();
//        mockHttpClient.DefaultRequestHeaders.Authorization.Scheme.Should().Be("Bearer");
//        mockHttpClient.DefaultRequestHeaders.Authorization.Parameter.Should().Be("dummy-token");
//    }

//    [Fact]
//    public async Task GetMembersAsync_ReturnsEmpty_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetMembersAsync_ReturnsEmpty_WhenResponseIsEmptyArray()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetMembersAsync_ShowsAlert_WhenNoMembersFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetMembersAsync(1, 10);

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert("No members found for the given filter and pagination."), Times.Never);
//    }

//    [Fact]
//    public async Task HandleErrorResponse_ShowsCorrectAlert_ForEachStatusCode()
//    {
//        var statusCodes = new Dictionary<HttpStatusCode, string>
//        {
//            { HttpStatusCode.BadRequest, "Bad request." },
//            { HttpStatusCode.Unauthorized, "401 Unauthorized." },
//            { HttpStatusCode.Forbidden, "403 Forbidden." },
//            { HttpStatusCode.NotFound, "404 Not Found." },
//            { HttpStatusCode.InternalServerError, "500 Internal Server Error." }
//        };

//        foreach (var kvp in statusCodes)
//        {
//            var responseMessage = new HttpResponseMessage(kvp.Key);
//            SetMessageHandler(responseMessage);

//            // Act
//            await memberService.GetMemberByIdAsync(Guid.NewGuid());

//            // Assert
//            mockAlertService.Verify(s => s.ShowAlert(kvp.Value), Times.Once);
//            mockAlertService.Invocations.Clear();
//        }
//    }

//    [Fact]
//    public async Task HandleErrorResponse_ShowsGenericAlert_ForOtherStatusCodes()
//    {
//        var responseMessage = new HttpResponseMessage((HttpStatusCode)418) // I'm a teapot
//        {
//            ReasonPhrase = "I'm a teapot"
//        };
//        SetMessageHandler(responseMessage);

//        await memberService.GetMemberByIdAsync(Guid.NewGuid());

//        mockAlertService.Verify(s => s.ShowAlert("Error: I'm a teapot"), Times.Once);
//    }

//    [Fact]
//    public async Task GetAllExistingMembersAsync_ReturnsEmpty_WhenResponseIsEmptyArray()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllExistingMembersAsync();

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsEmpty_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetAllMembershipsAsync();

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ReturnsEmpty_WhenResponseIsNull()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimsByMemberIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeEmpty();
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ShowsAlert_WhenNoClaimsFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimsByMemberIdAsync(Guid.NewGuid());

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateClaimAsync_DoesNotShowAlert_WhenClaimIsUpdated()
//    {
//        // Arrange
//        var claimUpdate = new ClaimToUpdate { Id = Guid.NewGuid() };
//        var claimRead = new ClaimReadDto { Id = claimUpdate.Id };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(claimRead))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        await memberService.UpdateClaimAsync(claimUpdate);

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert(It.IsAny<string>()), Times.Never);
//    }

//    [Fact]
//    public async Task UpdateClaimAsync_ShowsAlert_WhenNoClaimFound()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("null")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        await memberService.UpdateClaimAsync(new ClaimToUpdate { Id = Guid.NewGuid() });

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    [Fact]
//    public async Task UpdateClaimAsync_ShowsAlert_OnFailureResponse()
//    {
//        // Arrange
//        var failure = new { Detail = "Update failed" };
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.InternalServerError)
//        {
//            Content = new StringContent(JsonConvert.SerializeObject(failure))
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        await memberService.UpdateClaimAsync(new ClaimToUpdate { Id = Guid.NewGuid() });

//        // Assert
//        mockAlertService.Verify(s => s.ShowAlert("500 Internal Server Error."), Times.Once);
//    }

//    [Fact]
//    public async Task GetClaimsByMemberIdAsync_ReturnsEmpty_WhenResponseIsEmptyArray()
//    {
//        // Arrange
//        var responseMessage = new HttpResponseMessage(HttpStatusCode.OK)
//        {
//            Content = new StringContent("[]")
//        };
//        SetMessageHandler(responseMessage);

//        // Act
//        var result = await memberService.GetClaimsByMemberIdAsync(Guid.NewGuid());

//        // Assert
//        result.Should().BeEmpty();
//        mockAlertService.Verify(s => s.ShowAlert("No claim found"), Times.Once);
//    }

//    private void SetMessageHandler(HttpResponseMessage response)
//    {
//        httpMessageHandler.Protected().Setup<Task<HttpResponseMessage>>("SendAsync",
//           ItExpr.IsAny<HttpRequestMessage>(), ItExpr.IsAny<CancellationToken>())
//           .ReturnsAsync(response).Verifiable();
//    }
//}
