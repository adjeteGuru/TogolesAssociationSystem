using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Stripe;
using Stripe.Checkout;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.DTOs;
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
    private readonly Mock<IStripePaymentService> _paymentServiceMock;
    private readonly Mock<IOptionsSnapshot<StripeSettings>> _optionsMock;

    public MembershipControllerTests()
    {
        _memberServiceMock = new Mock<IMemberService>();
        _membershipServiceMock = new Mock<IMembershipService>();
        _campaignServiceMock = new Mock<ICampaignService>();
        _loggerMock = new Mock<ILogger<MembershipController>>();
        _paymentServiceMock = new Mock<IStripePaymentService>();
        _optionsMock = new Mock<IOptionsSnapshot<StripeSettings>>();
        _optionsMock.Setup(o => o.Value).Returns(new StripeSettings { WebhookSecret = "whsec_test" });
    }

    [Fact]
    public async Task GetMembershipById_ReturnsNotFound_WhenMembershipNotFound()
    {
        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Contribution)null);

        var result = await controller.GetMembershipById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetMembershipById_ReturnsOk_WhenMembershipFound()
    {
        var membership = new Contribution { Id = Guid.NewGuid() };
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(membership.Id)).ReturnsAsync(membership);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.GetMembershipById(membership.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(membership, ok.Value);
    }

    [Fact]
    public async Task GetMembershipById_ReturnsInternalServerError_OnException()
    {
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(It.IsAny<Guid>())).ThrowsAsync(new Exception("Test"));

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.GetMembershipById(Guid.NewGuid());

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsBadRequest_WhenInputInvalid()
    {
        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Invalid membership contribution data.", badRequest.Value);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsNotFound_WhenMemberNotFound()
    {
        var dto = new ContributionToAdd
        {
            MemberFirstName = "John",
            MemberLastName = "Doe",
            CampaignId = Guid.NewGuid(),
            Amount = 100
        };
        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync((Member)null);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(dto);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("Member not found.", notFound.Value);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsBadRequest_WhenCampaignNotFound()
    {
        var dto = new ContributionToAdd
        {
            MemberFirstName = "John",
            MemberLastName = "Doe",
            CampaignId = Guid.NewGuid(),
            Amount = 100
        };
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync((Campaign)null);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(dto);

        Assert.IsType<BadRequestResult>(result.Result);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsBadRequest_WhenPaymentSessionFails()
    {
        var dto = new ContributionToAdd
        {
            MemberFirstName = "John",
            MemberLastName = "Doe",
            CampaignId = Guid.NewGuid(),
            Amount = 100,
            DateOfContribution = DateTime.UtcNow
        };
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
        var campaign = new Campaign { CampaignName = "Test Campaign" };
        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync(campaign);
        _paymentServiceMock.Setup(s => s.CreateCheckoutSession(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((Session)null);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(dto);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Payment could not be processed.", badRequest.Value);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsCreatedAtAction_WhenSuccess()
    {
        var dto = new ContributionToAdd
        {
            MemberFirstName = "John",
            MemberLastName = "Doe",
            CampaignId = Guid.NewGuid(),
            Amount = 100,
            DateOfContribution = DateTime.UtcNow
        };
        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
        var campaign = new Campaign { CampaignName = "Test Campaign" };
        var session = new Session { Id = "sess_123", Url = "https://stripe.com/session" };
        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        _campaignServiceMock.Setup(s => s.GetCampaignByIdAsync(dto.CampaignId)).ReturnsAsync(campaign);
        _paymentServiceMock.Setup(s => s.CreateCheckoutSession(It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(session);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(dto);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(MembershipController.GetMembershipById), created.ActionName);
        var returnedDto = Assert.IsType<ContributionReadDto>(created.Value);
        Assert.Equal(session.Url, returnedDto.PaymentUrl);
    }

    [Fact]
    public async Task CreateMembershipAsync_ReturnsInternalServerError_OnException()
    {
        var dto = new ContributionToAdd
        {
            MemberFirstName = "John",
            MemberLastName = "Doe",
            CampaignId = Guid.NewGuid(),
            Amount = 100
        };
        _memberServiceMock.Setup(s => s.RetrieveMember(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("Test"));

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.CreateMembershipAsync(dto);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsNotFound_WhenNoMemberships()
    {
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(new List<Contribution>());

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.GetAllMembershipsAsync();

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsOk_WhenMembershipsExist()
    {
        var memberships = new List<Contribution> { new Contribution { Id = Guid.NewGuid() } };
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(memberships);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.GetAllMembershipsAsync();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(memberships, ok.Value);
    }

    [Fact]
    public async Task GetAllMembershipsAsync_ReturnsInternalServerError_OnException()
    {
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ThrowsAsync(new Exception("Test"));

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        var result = await controller.GetAllMembershipsAsync();

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task Post_CreateWebhook_ReturnsOk()
    {
        var dto = new ContributionToUpdate { Id = Guid.NewGuid() };

        _membershipServiceMock.Setup(s => s.MarkContributionAsPaidAsync(dto.Id)).Returns(Task.CompletedTask);

        // Mock the Stripe event construction
        var stripeEvent = new Event
        {
            Type = "payment_intent.succeeded"
        };
        _paymentServiceMock.Setup(p => p.ConstructWebhookEvent(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns(stripeEvent);

        var controller = new MembershipController(
            _memberServiceMock.Object,
            _membershipServiceMock.Object,
            _campaignServiceMock.Object,
            _loggerMock.Object,
            _paymentServiceMock.Object,
            _optionsMock.Object);

        // Setup HTTP context with headers and body
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["Stripe-Signature"] = "test_signature";
        var payload = "{\"type\":\"payment_intent.succeeded\",\"data\":{\"object\":{}}}";
        var bodyBytes = System.Text.Encoding.UTF8.GetBytes(payload);
        httpContext.Request.Body = new System.IO.MemoryStream(bodyBytes);
        httpContext.Request.ContentType = "application/json";

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = httpContext
        };

        var result = await controller.Post(dto);

        Assert.IsType<OkResult>(result);
    }
}
