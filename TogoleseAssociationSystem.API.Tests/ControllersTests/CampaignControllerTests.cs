using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
    private readonly Mock<ILogger<CampaignController>> _loggerMock;

    public CampaignControllerTests()
    {
        _campaignServiceMock = new Mock<ICampaignService>();
        _claimServiceMock = new Mock<IClaimService>();
        _memberServiceMock = new Mock<IMemberService>();
        _loggerMock = new Mock<ILogger<CampaignController>>();
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenDtoIsNull()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        IActionResult result = await controller.Post(null);
        BadRequestResult badRequest = Assert.IsType<BadRequestResult>(result);
        Assert.IsType<BadRequestResult>(badRequest);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenCampaignNameIsNullOrWhitespace()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = " " };
        IActionResult result = await controller.Post(dto);
        BadRequestResult badRequest = Assert.IsType<BadRequestResult>(result);
        Assert.IsType<BadRequestResult>(badRequest);
    }

    [Fact]
    public async Task Post_ReturnsBadRequest_WhenFullNameIsInvalid()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = "Test", FullName = "SingleName" };
        IActionResult result = await controller.Post(dto);
        BadRequestResult badRequest = Assert.IsType<BadRequestResult>(result);
        Assert.IsType<BadRequestResult>(badRequest);
    }

    [Fact]
    public async Task Post_ReturnsNotFound_WhenMemberNotFound()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe" };
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync((Member)null);
        IActionResult result = await controller.Post(dto);
        NotFoundResult notFound = Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Post_ReturnsConflict_WhenClaimAlreadyExists()
    {
        Guid memberId = Guid.NewGuid();
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        Member member = new Member { Id = memberId, FirstName = "John", LastName = "Doe", Claims = new List<Claim> { new Claim { MemberId = memberId, ClaimType = ClaimType.Death } } };
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        IActionResult result = await controller.Post(dto);
        ConflictResult conflict = Assert.IsType<ConflictResult>(result);
    }

    [Fact]
    public async Task Post_ReturnsCreatedAtAction_WhenCampaignCreated()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        Guid memberId = Guid.NewGuid();
        Member member = new Member { Id = memberId, FirstName = "John", LastName = "Doe", Claims = new List<Claim>() };
        Campaign campaign = new Campaign { CampaignName = "Test" };
        Claim claim = new Claim { Id = Guid.NewGuid(), MemberId = memberId, ClaimType = ClaimType.Death };
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ReturnsAsync(member);
        _claimServiceMock.Setup(c => c.CreateClaimAsync(It.IsAny<Claim>())).Returns(Task.CompletedTask);
        _claimServiceMock.Setup(c => c.GetClaimByIdAsync(It.IsAny<Guid>())).ReturnsAsync(claim);
        _campaignServiceMock.Setup(c => c.OpenNewCampaignAsync(It.IsAny<Campaign>(), It.IsAny<string>())).Returns(Task.CompletedTask);
        IActionResult result = await controller.Post(dto);
        CreatedAtActionResult created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(CampaignController.GetCampaignById), created.ActionName);
    }

    [Fact]
    public async Task Post_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToAddDto dto = new CampaignToAddDto { CampaignName = "Test", FullName = "John Doe", ClaimType = ClaimType.Death, StartDate = DateTime.UtcNow };
        _memberServiceMock.Setup(m => m.RetrieveMember("John", "Doe")).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.Post(dto);
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsOk_WhenCampaignsExist()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        List<Campaign> campaigns = new List<Campaign> { new Campaign { CampaignName = "Test" } };
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ReturnsAsync(campaigns);
        IActionResult result = await controller.GetAllOpenedCampaignsAsync();
        OkObjectResult ok = Assert.IsType<OkObjectResult>(result);
        var dtos = Assert.IsAssignableFrom<IEnumerable<CampaignReadDto>>(ok.Value);
        Assert.Single(dtos);
        Assert.Equal(campaigns[0].CampaignName, dtos.First().CampaignName);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsNotFound_WhenNoCampaigns()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ReturnsAsync(new List<Campaign>());
        IActionResult result = await controller.GetAllOpenedCampaignsAsync();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllOpenedCampaignsAsync_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllOpenedCampaignsAsync()).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.GetAllOpenedCampaignsAsync();
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsOk_WhenCampaignsExist()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        List<Campaign> campaigns = new List<Campaign> { new Campaign { CampaignName = "Closed" } };
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ReturnsAsync(campaigns);
        IActionResult result = await controller.GetAllClosedCampaignsAsync();
        OkObjectResult ok = Assert.IsType<OkObjectResult>(result);
        var dtos = Assert.IsAssignableFrom<IEnumerable<CampaignReadDto>>(ok.Value);
        Assert.Single(dtos);
        Assert.Equal(campaigns[0].CampaignName, dtos.First().CampaignName);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsNotFound_WhenNoCampaigns()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ReturnsAsync(new List<Campaign>());
        IActionResult result = await controller.GetAllClosedCampaignsAsync();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetAllClosedCampaignsAsync_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.GetAllClosedCampaignsAsync()).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.GetAllClosedCampaignsAsync();
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsOk_WhenCampaignFound()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        Guid id = Guid.NewGuid();
        Campaign campaign = new Campaign { CampaignName = "Test", Id = id };
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ReturnsAsync(campaign);
        IActionResult result = await controller.GetCampaignById(id);
        OkObjectResult ok = Assert.IsType<OkObjectResult>(result);
        var dto = Assert.IsType<CampaignReadDto>(ok.Value);
        Assert.Equal(campaign.Id, dto.Id);
        Assert.Equal(campaign.CampaignName, dto.CampaignName);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsNotFound_WhenCampaignNotFound()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        Guid id = Guid.NewGuid();
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ReturnsAsync((Campaign)null);
        IActionResult result = await controller.GetCampaignById(id);
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetCampaignById_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        Guid id = Guid.NewGuid();
        _campaignServiceMock.Setup(c => c.GetCampaignByIdAsync(id)).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.GetCampaignById(id);
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsOk_WhenClosed()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToUpdateDto dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ReturnsAsync(true);
        _campaignServiceMock.Setup(c => c.CloseCampaignByIdAsync(dto.Id)).Returns(Task.CompletedTask);
        IActionResult result = await controller.CloseCampaign(dto.Id, dto);
        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsBadRequest_WhenCannotClose()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToUpdateDto dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ReturnsAsync(false);
        IActionResult result = await controller.CloseCampaign(dto.Id, dto);
        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task CloseCampaign_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        CampaignToUpdateDto dto = new CampaignToUpdateDto { Id = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.CanCloseCampaignAsync(dto.Id)).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.CloseCampaign(dto.Id, dto);
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsOk_WhenLogsExist()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        List<UnpaidContributionLog> logs = new List<UnpaidContributionLog> { new UnpaidContributionLog() };
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ReturnsAsync(logs);
        IActionResult result = await controller.GetUnpaidContributionLogs();
        OkObjectResult ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(logs, ok.Value);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsNotFound_WhenNoLogs()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ReturnsAsync(new List<UnpaidContributionLog>());
        IActionResult result = await controller.GetUnpaidContributionLogs();
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task GetUnpaidContributionLogs_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        _campaignServiceMock.Setup(c => c.FetchUnpaidContributionLogs()).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.GetUnpaidContributionLogs();
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsBadRequest_WhenDtoInvalid()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        UnpaidToRemoveDto dto = new UnpaidToRemoveDto { MemberId = Guid.Empty, CampaignId = Guid.Empty };
        IActionResult result = await controller.RemoveUnpaidContributionLog(dto);
        BadRequestResult badRequest = Assert.IsType<BadRequestResult>(result);
        Assert.IsType<BadRequestResult>(badRequest);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsOk_WhenRemoved()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        UnpaidToRemoveDto dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.RemoveUnpaidContributionLogAsync(dto.MemberId, dto.CampaignId)).Returns(Task.CompletedTask);
        IActionResult result = await controller.RemoveUnpaidContributionLog(dto);
        Assert.IsType<OkResult>(result);
    }

    [Fact]
    public async Task RemoveUnpaidContributionLog_ReturnsInternalServerError_OnException()
    {
        CampaignController controller = new CampaignController(_campaignServiceMock.Object, _claimServiceMock.Object, _memberServiceMock.Object, _loggerMock.Object);
        UnpaidToRemoveDto dto = new UnpaidToRemoveDto { MemberId = Guid.NewGuid(), CampaignId = Guid.NewGuid() };
        _campaignServiceMock.Setup(c => c.RemoveUnpaidContributionLogAsync(dto.MemberId, dto.CampaignId)).ThrowsAsync(new Exception("Test exception"));
        IActionResult result = await controller.RemoveUnpaidContributionLog(dto);
        ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }
}
