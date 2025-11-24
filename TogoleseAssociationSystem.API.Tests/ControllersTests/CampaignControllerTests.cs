using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using Xunit;

namespace TogoleseSolidarity.API.Tests.ControllersTests;

public class CampaignControllerTests
{
    private readonly Mock<ICampaignService> _campaignServiceMock;
    private readonly Mock<IClaimService> _claimServiceMock;
    private readonly Mock<IMemberService> _memberServiceMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<ILogger<CampaignController>> _loggerMock;

    public CampaignControllerTests()
    {
        _campaignServiceMock = new Mock<ICampaignService>();
        _claimServiceMock = new Mock<IClaimService>();
        _memberServiceMock = new Mock<IMemberService>();
        _mapperMock = new Mock<IMapper>();
        _loggerMock = new Mock<ILogger<CampaignController>>();
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenDtoIsNull()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var result = await controller.Post(null);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Invalid campaign data.", badRequest.Value);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenCampaignNameIsNullOrWhitespace()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = " " };
        var result = await controller.Post(dto);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Invalid campaign data.", badRequest.Value);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenFullNameIsInvalid()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = "Test", FullName = "SingleName" };
        var result = await controller.Post(dto);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("FullName must include at least a first name and a last name.", badRequest.Value);
    }

    [Fact]
    public async Task Post_ReturnsNotFound_WhenMemberNotFound()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe" };
        _mapperMock.Setup(m => m.Map<Campaign>(It.IsAny<CampaignToAddDto>())).Returns(new Campaign { CampaignName = "Test" });
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync((Member)null);
        var result = await controller.Post(dto);
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Member not found.", notFound.Value);
    }

    [Fact]
    public async Task Post_ReturnsConflict_WhenClaimAlreadyExists()
    {
        var memberId = Guid.NewGuid();
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        var member = new Member { Id = memberId, FirstName = "John", LastName = "Doe", Claims = new List<Claim> { new Claim { MemberId = memberId, ClaimType = ClaimType.Death } } };
        _mapperMock.Setup(m => m.Map<Campaign>(It.IsAny<CampaignToAddDto>())).Returns(new Campaign { CampaignName = "Test" });
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        var result = await controller.Post(dto);
        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal("A claim of this type already exists for the member.", conflict.Value);
    }

    [Fact]
    public async Task Post_ReturnsCreatedAtAction_WhenCampaignCreated()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        var memberId = Guid.NewGuid();
        var member = new Member { Id = memberId, FirstName = "John", LastName = "Doe", Claims = new List<Claim>() };
        var campaign = new Campaign { CampaignName = "Test" };
        var claim = new Claim { Id = Guid.NewGuid(), MemberId = memberId, ClaimType = ClaimType.Death };
        _mapperMock.Setup(m => m.Map<Campaign>(It.IsAny<CampaignToAddDto>())).Returns(campaign);
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        _claimServiceMock.Setup(c => c.CreateClaimAsync(It.IsAny<Claim>())).Returns(Task.CompletedTask);
        _claimServiceMock.Setup(c => c.GetClaimByIdAsync(It.IsAny<Guid>())).ReturnsAsync(claim);
        _campaignServiceMock.Setup(c => c.OpenNewCampaignAsync(It.IsAny<Campaign>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        var result = await controller.Post(dto);
        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(CampaignController.GetCampaignById), created.ActionName);
    }

    [Fact]
    public async Task Post_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        _mapperMock.Setup(m => m.Map<Campaign>(It.IsAny<CampaignToAddDto>())).Throws(new Exception("Test exception"));
        var result = await controller.Post(dto);
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsOk_WhenCampaignsExist()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var campaigns = new List<Campaign> { new Campaign { CampaignName = "Test" } };
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ReturnsAsync(campaigns);
        var result = await controller.GetAllOpenedCampaignsAsync();
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(campaigns, ok.Value);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsNotFound_WhenNoCampaigns()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ReturnsAsync(new List<Campaign>());
        var result = await controller.GetAllOpenedCampaignsAsync();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.GetAllOpenedCampaignsAsync();
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsOk_WhenCampaignsExist()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var campaigns = new List<Campaign> { new Campaign { CampaignName = "Closed" } };
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ReturnsAsync(campaigns);
        var result = await controller.GetAllClosedCampaignsAsync();
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(campaigns, ok.Value);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsNotFound_WhenNoCampaigns()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ReturnsAsync(new List<Campaign>());
        var result = await controller.GetAllClosedCampaignsAsync();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.GetAllClosedCampaignsAsync();
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsOk_WhenCampaignFound()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var id = Guid.NewGuid();
        var campaign = new Campaign { CampaignName = "Test", Id = id };
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ReturnsAsync(campaign);
        var result = await controller.GetCampaignById(id);
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(campaign, ok.Value);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsNotFound_WhenCampaignNotFound()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var id = Guid.NewGuid();
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ReturnsAsync((Campaign)null);
        var result = await controller.GetCampaignById(id);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var id = Guid.NewGuid();
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.GetCampaignById(id);
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsOk_WhenClosed()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ReturnsAsync(true);
        _campaignServiceMock.Setup(c => c.CloseCampaignByIdAsync(dto.Id)).Returns(Task.CompletedTask);
        var result = await controller.CloseCampaign(dto.Id, dto);
        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsBadRequest_WhenCannotClose()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ReturnsAsync(false);
        var result = await controller.CloseCampaign(dto.Id, dto);
        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.CloseCampaign(dto.Id, dto);
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsOk_WhenLogsExist()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var logs = new List<UnpaidContributionLog> { new UnpaidContributionLog() };
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ReturnsAsync(logs);
        var result = await controller.GetUnpaidContributionLogs();
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(logs, ok.Value);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsNotFound_WhenNoLogs()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ReturnsAsync(new List<UnpaidContributionLog>());
        var result = await controller.GetUnpaidContributionLogs();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.GetUnpaidContributionLogs();
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsBadRequest_WhenDtoInvalid()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new UnpaidToRemoveDto { MemberId = Guid.Empty, CampaignId = Guid.Empty };
        var result = await controller.RemoveUnpaidContributionLog(dto);
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Invalid data provided.", badRequest.Value);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsOk_WhenRemoved()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.RemoveUnpaidContributionLogAsync(dto.MemberId, dto.CampaignId)).Returns(Task.CompletedTask);
        var result = await controller.RemoveUnpaidContributionLog(dto);
        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsInternalServerError_OnException()
    {
        var controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.RemoveUnpaidContributionLogAsync(dto.MemberId, dto.CampaignId)).ThrowsAsync(new Exception("Test exception"));
        var result = await controller.RemoveUnpaidContributionLog(dto);
        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }
}
