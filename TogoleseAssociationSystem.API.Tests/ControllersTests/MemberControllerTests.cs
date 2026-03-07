using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoMapper;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using Xunit;

namespace TogoleseSolidarity.API.Tests.ControllersTests;

public class MemberControllerTests
{
    private readonly Mock<IMemberService> _memberServiceMock;
    private readonly Mock<IMembershipService> _membershipServiceMock;
    private readonly Mock<IClaimService> _claimServiceMock;
    private readonly Mock<ICampaignService> _campaignServiceMock;
    private readonly Mock<IMapper> _mapperMock;
    private readonly Mock<ILogger<MemberController>> _loggerMock;

    public MemberControllerTests()
    {
        _memberServiceMock = new Mock<IMemberService>();
        _membershipServiceMock = new Mock<IMembershipService>();
        _claimServiceMock = new Mock<IClaimService>();
        _campaignServiceMock = new Mock<ICampaignService>();
        _mapperMock = new Mock<IMapper>();
        _loggerMock = new Mock<ILogger<MemberController>>();
    }

    [Fact]  
    public async Task GetAllMembersAsync_ReturnsOk_WhenMembersExist()
    {
        var members = new List<Member> { new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" , Email = "john@test.com" } };
        _memberServiceMock.Setup(s => s.GetMembersAsync(null, 1, 20)).ReturnsAsync(members);
        _memberServiceMock.Setup(s => s.CountMembersAsync(null)).ReturnsAsync(1);
        _membershipServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(new List<Contribution>());
        _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        var result = await controller.GetAllMembersAsync(null, 1, 30);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(members, ok.Value);
    }

    [Fact]
    public async Task GetAllMembersAsync_ReturnsOk_WhenNoMembers()
    {
        _memberServiceMock.Setup(s => s.GetMembersAsync(null, 1, 20)).ReturnsAsync(new List<Member>());
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var result = await controller.GetAllMembersAsync(null, 1, 30);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Empty((IEnumerable<Member>)ok.Value);
    }

    [Fact]
    public async Task GetAllMembersAsync_ReturnsInternalServerError_OnException()
    {
        _memberServiceMock.Setup(s => s.GetMembersAsync(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>())).ThrowsAsync(new Exception("Test"));
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };

        var result = await controller.GetAllMembersAsync(null, 1, 30);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetAll_ReturnsOk_WhenMembersExist()
    {
        var members = new List<Member> { new Member { Id = Guid.NewGuid() } };
        _memberServiceMock.Setup(s => s.GetAllExistingMembersAsync()).ReturnsAsync(members);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(members, ok.Value);
    }

    [Fact]
    public async Task GetAll_ReturnsOk_WhenNoMembers()
    {
        _memberServiceMock.Setup(s => s.GetAllExistingMembersAsync()).ReturnsAsync(new List<Member>());
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Empty((IEnumerable<Member>)ok.Value);
    }

    [Fact]
    public async Task GetAll_ReturnsInternalServerError_OnException()
    {
        _memberServiceMock.Setup(s => s.GetAllExistingMembersAsync()).ThrowsAsync(new Exception("Test"));
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetAll();

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetMemberById_ReturnsOk_WhenMemberFound()
    {
        var member = new Member { Id = Guid.NewGuid() };
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(member.Id)).ReturnsAsync(member);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var result = await controller.GetMemberById(member.Id);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(member, ok.Value);
    }

    [Fact]
    public async Task GetMemberById_ReturnsNotFound_WhenMemberNotFound()
    {
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Member)null);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
        var result = await controller.GetMemberById(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetMemberById_ReturnsInternalServerError_OnException()
    {
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(It.IsAny<Guid>())).ThrowsAsync(new Exception("Test"));
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetMemberById(Guid.NewGuid());

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task CreateNewMemberAsync_ReturnsBadRequest_WhenMemberToAddIsNull()
    {
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CreateNewMemberAsync(null);

        Assert.IsType<BadRequestResult>(result.Result);
    }

    //[Fact]
    //public async Task CreateNewMemberAsync_ReturnsOk_WhenMemberExists()
    //{
    //    var memberToAdd = new MemberToAdd { FirstName = "John", LastName = "Doe", Email = "john@doe.com" };
    //    var existingId = Guid.NewGuid();
    //    _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync("John", "Doe", "john@doe.com")).ReturnsAsync(existingId);

    //    var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

    //    var result = await controller.CreateNewMemberAsync(memberToAdd);

    //    var ok = Assert.IsType<OkObjectResult>(result.Result);
    //    // Fix: Cast to IDictionary to access the Id property safely
    //    var valueDict = ok.Value as IDictionary<string, object>;
    //    Assert.NotNull(valueDict);
    //    Assert.Equal(existingId, valueDict["Id"]);
    //    var valueDict = ok.Value as IDictionary<string, object>;
    //    Assert.NotNull(valueDict);
    //    Assert.Equal(existingId, valueDict["Id"]);
    //    var valueDict = ok.Value as IDictionary<string, object>;
    //    Assert.NotNull(valueDict);
    //    Assert.Equal(existingId, valueDict["Id"]);
    //    var valueDict = ok.Value as IDictionary<string, object>;
    //    Assert.NotNull(valueDict);
    //    Assert.Equal(existingId, valueDict["Id"]);
    //    }

    [Fact]
    public async Task CreateNewMemberAsync_ReturnsCreatedAtAction_WhenNewMemberCreated()
    {
        var memberToAdd = new MemberToAdd { FirstName = "John", LastName = "Doe", Email = "john@doe.com" };
        var member = new Member { Id = Guid.NewGuid() };
        _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync("John", "Doe", "john@doe.com")).ReturnsAsync((Guid?)null);
        _mapperMock.Setup(m => m.Map<Member>(memberToAdd)).Returns(member);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CreateNewMemberAsync(memberToAdd);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(MemberController.GetMemberById), created.ActionName);
        Assert.Equal(member, created.Value);
    }

    [Fact]
    public async Task CreateNewMemberAsync_ReturnsInternalServerError_OnException()
    {
        var memberToAdd = new MemberToAdd { FirstName = "John", LastName = "Doe", Email = "john@doe.com" };
        _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("Test"));

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CreateNewMemberAsync(memberToAdd);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task CheckExistMemberByName_ReturnsOk_WhenMemberFound()
    {
        var memberId = Guid.NewGuid();
        _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync("John", "Doe", null)).ReturnsAsync(memberId);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CheckExistMemberByName("John", "Doe");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(memberId, ok.Value);
    }

    [Fact]
    public async Task CheckExistMemberByName_ReturnsNotFound_WhenMemberNotFound()
    {
        _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync("John", "Doe", null)).ReturnsAsync((Guid?)null);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CheckExistMemberByName("John", "Doe");

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task CheckExistMemberByName_ReturnsInternalServerError_OnException()
    {
        _memberServiceMock.Setup(s => s.CheckExistMemberByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("Test"));

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.CheckExistMemberByName("John", "Doe");

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsBadRequest_WhenDtoIsNull()
    {
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(Guid.NewGuid(), null);

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsBadRequest_WhenIdMismatch()
    {
        var dto = new MemberUpdateDto { Id = Guid.NewGuid() };
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(Guid.NewGuid(), dto);

        Assert.IsType<BadRequestResult>(result);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsNotFound_WhenMemberNotFound()
    {
        var id = Guid.NewGuid();
        var dto = new MemberUpdateDto { Id = id };
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(id)).ReturnsAsync((Member)null);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(id, dto);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsConflict_OnDbUpdateConcurrencyException()
    {
        var id = Guid.NewGuid();
        var dto = new MemberUpdateDto { Id = id };
        var member = new Member { Id = id };
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(id)).ReturnsAsync(member);
        _mapperMock.Setup(m => m.Map(dto, member));
        _memberServiceMock.Setup(s => s.UpdateMember(member)).ThrowsAsync(new DbUpdateConcurrencyException());

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(id, dto);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal("The member was updated by another user. Please reload and try again.", conflict.Value);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsNoContent_WhenPatched()
    {
        var id = Guid.NewGuid();
        var dto = new MemberUpdateDto { Id = id };
        var member = new Member { Id = id };
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(id)).ReturnsAsync(member);
        _mapperMock.Setup(m => m.Map(dto, member));
        _memberServiceMock.Setup(s => s.UpdateMember(member)).Returns(Task.CompletedTask);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(id, dto);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task PatchMemberAsync_ReturnsInternalServerError_OnException()
    {
        var id = Guid.NewGuid();
        var dto = new MemberUpdateDto { Id = id };
        var member = new Member { Id = id };
        _memberServiceMock.Setup(s => s.GetMemberByIdAsync(id)).ReturnsAsync(member);
        _mapperMock.Setup(m => m.Map(dto, member));
        _memberServiceMock.Setup(s => s.UpdateMember(member)).ThrowsAsync(new Exception("Test"));

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.PatchMemberAsync(id, dto);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task UpdateContributionStatus_ReturnsBadRequest_WhenDtoIsNull()
    {
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.UpdateContributionStatus(null);

        Assert.IsType<BadRequestResult>(result.Result);
    }

    [Fact]
    public async Task UpdateContributionStatus_ReturnsBadRequest_WhenContributionIdIsEmpty()
    {
        var dto = new UpdateUnpaidMemberContributionStatusDto { ContributionId = Guid.Empty };
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.UpdateContributionStatus(dto);

        Assert.IsType<BadRequestResult>(result.Result);
    }

    [Fact]
    public async Task UpdateContributionStatus_ReturnsNoContent_WhenContributionCreated()
    {
        var dto = new UpdateUnpaidMemberContributionStatusDto
        {
            ContributionId = Guid.NewGuid(),
            MemberId = Guid.NewGuid(),
            Amount = 100,
            Currency = "USD",
            DateOfContribution = DateTime.UtcNow,
            PaymentStatus = PaymentStatus.Paid,
            CampaignId = Guid.NewGuid()
        };
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(dto.ContributionId)).ReturnsAsync((Contribution)null);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.UpdateContributionStatus(dto);

        Assert.IsType<NoContentResult>(result.Result);
    }

    [Fact]
    public async Task UpdateContributionStatus_ReturnsInternalServerError_OnException()
    {
        var dto = new UpdateUnpaidMemberContributionStatusDto
        {
            ContributionId = Guid.NewGuid(),
            MemberId = Guid.NewGuid(),
            Amount = 100,
            Currency = "USD",
            DateOfContribution = DateTime.UtcNow,
            PaymentStatus = PaymentStatus.Paid,
            CampaignId = Guid.NewGuid()
        };
        _membershipServiceMock.Setup(s => s.GetMembershipByIdAsync(dto.ContributionId)).ThrowsAsync(new Exception("Test"));

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.UpdateContributionStatus(dto);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsBadRequest_WhenEmailIsNullOrEmpty()
    {
        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetMemberByEmail(null);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal("Email parameter is required.", badRequest.Value);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsOk_WhenMemberFound()
    {
        var member = new Member { Id = Guid.NewGuid(), Email = "john@doe.com" };
        _memberServiceMock.Setup(s => s.GetMemberByEmail("john@doe.com")).ReturnsAsync(member);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetMemberByEmail("john@doe.com");

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(member, ok.Value);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsNotFound_WhenMemberNotFound()
    {
        _memberServiceMock.Setup(s => s.GetMemberByEmail("john@doe.com")).ReturnsAsync((Member)null);

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetMemberByEmail("john@doe.com");

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task GetMemberByEmail_ReturnsInternalServerError_OnException()
    {
        _memberServiceMock.Setup(s => s.GetMemberByEmail(It.IsAny<string>())).ThrowsAsync(new Exception("Test"));

        var controller = new MemberController(_memberServiceMock.Object, _membershipServiceMock.Object, _claimServiceMock.Object, _campaignServiceMock.Object, _mapperMock.Object, _loggerMock.Object);

        var result = await controller.GetMemberByEmail("john@doe.com");

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
    }
}
