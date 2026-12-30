using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using Xunit;

namespace TogoleseSolidarity.API.Tests.ControllersTests;

public class MembershipControllerTests
{
    private readonly Mock<IMemberService> _memberServiceMock;
    private readonly Mock<IMembershipService> _membershipServiceMock;
    private readonly Mock<ICampaignService> _campaignServiceMock;
    private readonly Mock<ILogger<MembershipController>> _loggerMock;
    //private readonly Mock<IStripePaymentService> _paymentServiceMock;
    //private readonly Mock<IOptionsSnapshot<StripeSettings>> _optionsMock;
    //private readonly Mock<IWebHostEnvironment> _envMock;
    private readonly MembershipController _controller;

    public MembershipControllerTests()
    {
        _memberServiceMock = new Mock<IMemberService>();
        _membershipServiceMock = new Mock<IMembershipService>();
        _campaignServiceMock = new Mock<ICampaignService>();
        _loggerMock = new Mock<ILogger<MembershipController>>();
        //_paymentServiceMock = new Mock<IStripePaymentService>();
        //_optionsMock = new Mock<IOptionsSnapshot<StripeSettings>>();
        //_optionsMock.Setup(o => o.Value).Returns(new StripeSettings { WebhookSecret = "whsec_test" });
        //_envMock = new Mock<IWebHostEnvironment>();
        _controller = new MembershipController(
             _memberServiceMock.Object,
             _membershipServiceMock.Object,
             _campaignServiceMock.Object,
             _loggerMock.Object
             //_paymentServiceMock.Object,
             //_optionsMock.Object,
             //_envMock.Object
             );

        ClaimsPrincipal principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new System.Security.Claims.Claim("isAdmin", "true")], "Test"));
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = principal }
        };
    }

    [Fact]
    public async Task GetMembershipById_ReturnsNotFound_WhenMembershipNotFound()
    {
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Contribution)null);

        ActionResult<Contribution> result = await _controller.GetMembershipById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetMembershipById_ReturnsOk_WhenMembershipFound()
    {
        Contribution membership = new Contribution { Id = Guid.NewGuid(), MemberId = Guid.NewGuid() };
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(membership.Id)).ReturnsAsync(membership);
             
        ActionResult<Contribution> result = await _controller.GetMembershipById(membership.Id);

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(membership, ok.Value);
    }

    [Fact]
    public async Task GetMembershipById_ForbidsArchivedContribution()
    {
        Contribution membership = new Contribution { Id = Guid.NewGuid(), MemberId = null };
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(membership.Id)).ReturnsAsync(membership);

        ActionResult<Contribution> result = await _controller.GetMembershipById(membership.Id);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetMembershipById_ReturnsInternalServerError_OnException()
    {
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(It.IsAny<Guid>())).ThrowsAsync(new Exception("Test"));

        ActionResult<Contribution> result = await _controller.GetMembershipById(Guid.NewGuid());

        ObjectResult objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsBadRequest_WhenInputInvalid()
    //{
    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(null);

    //    BadRequestObjectResult badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
    //    Assert.Equal("Invalid membership contribution data.", badRequest.Value);
    //}

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsNotFound_WhenMemberNotFound()
    //{
    //    ContributionToAdd dto = new ContributionToAdd
    //    {
    //        MemberFirstName = "John",
    //        MemberLastName = "Doe",
    //        CampaignId = Guid.NewGuid(),
    //        Amount = 100
    //    };
    //    _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync((Member)null);

    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(dto);

    //    NotFoundObjectResult notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
    //    Assert.Equal("Member not found.", notFound.Value);
    //}

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsBadRequest_WhenCampaignNotFound()
    //{
    //    ContributionToAdd dto = new ContributionToAdd
    //    {
    //        MemberFirstName = "John",
    //        MemberLastName = "Doe",
    //        CampaignId = Guid.NewGuid(),
    //        Amount = 100
    //    };
    //    Member member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
    //    _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
    //    _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync((Campaign)null);

    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(dto);

    //    BadRequestObjectResult badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
    //    Assert.Equal("Campaign not found.", badRequest.Value);
    //}

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsBadRequest_WhenPaymentSessionFails()
    //{
    //    ContributionToAdd dto = new ContributionToAdd
    //    {
    //        MemberFirstName = "John",
    //        MemberLastName = "Doe",
    //        CampaignId = Guid.NewGuid(),
    //        Amount = 100,
    //        DateOfContribution = DateTime.UtcNow
    //    };
    //    Member member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
    //    Campaign campaign = new Campaign { CampaignName = "Test Campaign" };
    //    _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
    //    _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync(campaign);
    //    _paymentServiceMock.Setup(s => s.CreateCheckoutSession(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid>())).ReturnsAsync((Session)null);

    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(dto);

    //    BadRequestObjectResult badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
    //    Assert.Equal("Payment could not be processed.", badRequest.Value);
    //}

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsCreatedAtAction_WhenSuccess()
    //{
    //    ContributionToAdd dto = new ContributionToAdd
    //    {
    //        MemberFirstName = "John",
    //        MemberLastName = "Doe",
    //        CampaignId = Guid.NewGuid(),
    //        Amount = 100,
    //        DateOfContribution = DateTime.UtcNow
    //    };
    //    Member member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
    //    Campaign campaign = new Campaign { CampaignName = "Test Campaign" };
    //    Session session = new Session { Id = "sess_123", Url = "https://stripe.com/session" };
    //    _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
    //    _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync(campaign);
    //    _paymentServiceMock.Setup(s => s.CreateCheckoutSession(
    //        It.IsAny<long>(),
    //        It.IsAny<string>(),
    //        It.IsAny<string>(),
    //        It.IsAny<string>(),
    //        It.IsAny<string>(),
    //        It.IsAny<Guid>())).ReturnsAsync(session);

    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(dto);

    //    CreatedAtActionResult created = Assert.IsType<CreatedAtActionResult>(result.Result);
    //    Assert.Equal(nameof(MembershipController.GetMembershipById), created.ActionName);
    //    ContributionReadDto returnedDto = Assert.IsType<ContributionReadDto>(created.Value);
    //    Assert.Equal(session.Url, returnedDto.PaymentUrl);
    //}

    //[Fact]
    //public async Task CreateMembershipAsync_ReturnsInternalServerError_OnException()
    //{
    //    ContributionToAdd dto = new ContributionToAdd
    //    {
    //        MemberFirstName = "John",
    //        MemberLastName = "Doe",
    //        CampaignId = Guid.NewGuid(),
    //        Amount = 100
    //    };
    //    _memberServiceMock.Setup(s => s.RetrieveMember(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("Test"));

    //    ActionResult<ContributionReadDto> result = await _controller.CreateMembershipAsync(dto);

    //    ObjectResult objectResult = Assert.IsType<ObjectResult>(result.Result);
    //    Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    //}

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsNotFound_WhenNoMemberships()
    {
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(new List<Contribution>());

        ActionResult<IEnumerable<Contribution>> result = await _controller.GetAllMembershipsAsync();

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsOk_WhenMembershipsExist()
    {
        List<Contribution> memberships = new List<Contribution> { new Contribution { Id = Guid.NewGuid() } };
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(memberships);

        ActionResult<IEnumerable<Contribution>> result = await _controller.GetAllMembershipsAsync();

        OkObjectResult ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(memberships, ok.Value);
    }

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsInternalServerError_OnException()
    {
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ThrowsAsync(new Exception("Test"));

        ActionResult<IEnumerable<Contribution>> result = await _controller.GetAllMembershipsAsync();

        ObjectResult objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    //[Fact]
    //public async Task Post_CreateWebhook_ReturnsOk()
    //{
    //    ContributionToUpdate dto = new ContributionToUpdate { Id = Guid.NewGuid() };

    //    _membershipServiceMock.Setup(s => s.MarkContributionAsPaidAsync(dto.Id)).Returns(Task.CompletedTask);

    //    // Mock the Stripe event construction
    //    Event stripeEvent = new Event
    //    {
    //        Type = "payment_intent.succeeded"
    //    };
    //    _paymentServiceMock.Setup(p => p.ConstructWebhookEvent(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
    //        .Returns(stripeEvent);

    //    // Setup HTTP context with headers and body
    //    DefaultHttpContext httpContext = new DefaultHttpContext();
    //    httpContext.Request.Headers["Stripe-Signature"] = "test_signature";
    //    string payload = "{\"type\":\"payment_intent.succeeded\",\"data\":{\"object\":{}}}";
    //    byte[] bodyBytes = System.Text.Encoding.UTF8.GetBytes(payload);
    //    httpContext.Request.Body = new System.IO.MemoryStream(bodyBytes);
    //    httpContext.Request.ContentType = "application/json";

    //    _controller.ControllerContext = new ControllerContext
    //    {
    //        HttpContext = httpContext
    //    };

    //    var result = await _controller.StripeWebhook();

    //    Assert.IsType<OkResult>(result);
    //}
}
