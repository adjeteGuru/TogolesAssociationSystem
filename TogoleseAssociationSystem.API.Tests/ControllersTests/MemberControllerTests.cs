//using AutoMapper;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Extensions.Logging;
//using Moq;
//using System;
//using System.Collections.Generic;
//using System.Threading.Tasks;
//using TogoleseSolidarity.API.Controllers;
//using TogoleseSolidarity.Application.DTOs;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.Domain.Interfaces;
//using Xunit;

//namespace TogoleseSolidarity.API.Tests.ControllersTests;

//public class MemberControllerTests
//{
//    private readonly Guid memberId;
//    private readonly Mock<IMemberService> mockMemberService;
//    private readonly Mock<IMapper> mockMapper;
//    private readonly Mock<ILogger<MemberController>> logger;
//    private readonly MemberController memberController;

//    public MemberControllerTests()
//    {
//        memberId = Guid.NewGuid();
//        mockMemberService = new Mock<IMemberService>();
//        mockMapper = new Mock<IMapper>();
//        logger = new Mock<ILogger<MemberController>>();
//        memberController = new MemberController(mockMemberService.Object, mockMapper.Object, logger.Object);
//    }

//    [Fact]
//    public async Task GetAllMembersAsync_ReturnsOkResult_WhenNoMembersExist()
//    {
//        // Arrange
//        mockMemberService.Setup(service => service.GetMembersAsync(It.IsAny<string>(),0,0)).ReturnsAsync([new Member { Id = memberId, FirstName = "John", LastName = "Doe", Email = "john.doe@mail.com" }]);
//        mockMemberService.Setup(service => service.GetContributionsAsync()).ReturnsAsync(new List<MembershipContribution>());
//        mockMemberService.Setup(service => service.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

//        // Act
//        var result = await memberController.GetAllMembersAsync(null, 0, 0);

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.IsType<List<MemberRead>>(okResult.Value);
//    }

//    [Fact]
//    public async Task GetAllMembersAsync_ReturnsOkResult_WhenContributionsAndClaimsExist()
//    {
//        // Arrange
//        var members = new List<Member> { new Member() };
//        var contributions = new List<MembershipContribution> { new MembershipContribution() };
//        var claims = new List<Claim> { new Claim() };
//        mockMemberService.Setup(service => service.GetMembersAsync(It.IsAny<string>(),0,0)).ReturnsAsync(members);
//        mockMemberService.Setup(service => service.GetContributionsAsync()).ReturnsAsync(contributions);
//        mockMemberService.Setup(service => service.GetClaimsAsync()).ReturnsAsync(claims);

//        // Act
//        var result = await memberController.GetAllMembersAsync(null, 0, 0);

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.IsType<List<MemberRead>>(okResult.Value);
//    }

//    [Fact]
//    public async Task GetAllMembersAsync_ReturnsOkResult_WhenMembersExistWithPagination()
//    {
//        // Arrange
//        var members = new List<Member> { new Member { Id = memberId, FirstName = "John", LastName = "Doe", Email = "john.doe@mail.com" } };
//        mockMemberService.Setup(service => service.GetMembersAsync(It.IsAny<string>(), 1, 10)).ReturnsAsync(members);
//        mockMemberService.Setup(service => service.GetContributionsAsync()).ReturnsAsync(new List<MembershipContribution>());
//        mockMemberService.Setup(service => service.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

//        // Act
//        var result = await memberController.GetAllMembersAsync(null, 1, 10);

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        var memberList = Assert.IsType<List<MemberRead>>(okResult.Value);
//        Assert.Single(memberList);
//    }

//    [Fact]
//    public async Task GetMemberById_ReturnsInternalServerError_OnException()
//    {
//        // Arrange
//        var id = Guid.NewGuid();
//        mockMemberService.Setup(service => service.GetMemberByIdAsync(id)).ThrowsAsync(new Exception("Test exception"));

//        // Act
//        var result = await memberController.GetMemberById(id);

//        // Assert
//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task CreateNewMemberAsync_ReturnsCreatedAtActionResult_WhenMemberIsCreatedSuccessfully()
//    {
//        // Arrange
//        var memberToAdd = new MemberToAdd { FirstName = "Jane", LastName = "Doe", Email = "jane.doe@mail.com" };
//        var member = new Member { Id = memberId };
//        mockMapper.Setup(mapper => mapper.Map<Member>(memberToAdd)).Returns(member);
//        mockMemberService.Setup(service => service.CreateMember(member)).Returns(Task.CompletedTask);

//        // Act
//        var result = await memberController.CreateNewMemberAsync(memberToAdd);

//        // Assert
//        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result);
//        Assert.Equal(nameof(MemberController.GetMemberById), createdAtActionResult.ActionName);
//        Assert.Equal(memberId, createdAtActionResult.RouteValues["id"]);
//    }

//    [Fact]
//    public async Task CheckExistMemberByName_ReturnsOkResult_WhenMemberExists()
//    {
//        var member = new Member { Id = memberId, FirstName = "John", LastName = "Doe", Email = "john.doe@mail.com"};
//        mockMemberService.Setup(service => service.CheckExistMemberByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync(member.Id);

//        // Act
//        var result = await memberController.CheckExistMemberByName("John", "Doe");

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.Equal(memberId, okResult.Value);
//    }

//    [Fact]
//    public async Task CheckExistMemberByName_ReturnsNotFound_WhenMemberDoesNotExist()
//    {
//        // Arrange
//        mockMemberService.Setup(service => service.CheckExistMemberByDetailsAsync(null, It.IsAny<string>(), It.IsAny<string>())).ReturnsAsync((Guid?)null);

//        // Act
//        var result = await memberController.CheckExistMemberByName("John", "Doe");

//        // Assert
//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task CheckExistMemberByName_ReturnsInternalServerError_OnException()
//    {
//        // Arrange
//        mockMemberService.Setup(service => service.CheckExistMemberByDetailsAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("Test exception"));

//        // Act
//        var result = await memberController.CheckExistMemberByName("John", "Doe");

//        // Assert
//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task CreateNewMemberAsync_ReturnsBadRequest_WhenMemberToAddIsNull()
//    {
//        // Act
//        var result = await memberController.CreateNewMemberAsync(null);

//        // Assert
//        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
//        Assert.Equal("Member data is required.", badRequestResult.Value);
//    }

//    [Fact]
//    public async Task CreateNewMemberAsync_ReturnsInternalServerError_OnException()
//    {
//        // Arrange
//        var memberToAdd = new MemberToAdd();
//        mockMapper.Setup(mapper => mapper.Map<Member>(It.IsAny<MemberToAdd>())).Throws(new Exception("Test exception"));

//        // Act
//        var result = await memberController.CreateNewMemberAsync(memberToAdd);

//        // Assert
//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task UpdateMemberAsync_ReturnsBadRequest_WhenIdDoesNotMatch()
//    {
//        // Arrange
//        var memberUpdate = new MemberUpdateDto { Id = Guid.NewGuid() };

//        // Act
//        var result = await memberController.UpdateMemberAsync(Guid.NewGuid(), memberUpdate);

//        // Assert
//        Assert.IsType<BadRequestResult>(result);
//    }

//    [Fact]
//    public async Task UpdateMemberAsync_ReturnsNoContent_OnSuccess()
//    {
//        // Arrange
//        var id = Guid.NewGuid();
//        var memberUpdate = new MemberUpdateDto { Id = id, FirstName = "John", LastName = "Doe", Email = "john@mail.com" };
//        mockMapper.Setup(mapper => mapper.Map<Member>(It.IsAny<MemberUpdateDto>())).Throws(new Exception("Test exception"));
//        mockMemberService.Setup(x => x.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync(new Member { Id = id, FirstName = "John", LastName = "Doe", Email = "john@mail.com" });
//        // Act
//        var result = await memberController.UpdateMemberAsync(id, memberUpdate);

//        // Assert
//        var objectResult = Assert.IsType<NoContentResult>(result);
//        Assert.Equal(204, objectResult.StatusCode);
//    }

//    //end

//    [Fact]
//    public async Task GetAllMembersAsync_ReturnsOkResult_WhenMembersExist()
//    {
//        // Arrange
//        var members = new List<Member> { new Member() };
//        mockMemberService.Setup(service => service.GetMembersAsync(It.IsAny<string>(),0,0)).ReturnsAsync(members);
//        mockMemberService.Setup(service => service.GetContributionsAsync()).ReturnsAsync(new List<MembershipContribution>());
//        mockMemberService.Setup(service => service.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

//        // Act
//        var result = await memberController.GetAllMembersAsync(null, 0, 0);

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.IsType<List<MemberRead>>(okResult.Value);
//    }

//    [Fact]
//    public async Task GetMemberById_ReturnsOkResult_WhenMemberExists()
//    {
//        // Arrange
//        var member = new Member();
//        mockMemberService.Setup(service => service.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync(member);
//        mockMapper.Setup(mapper => mapper.Map<MemberRead>(It.IsAny<Member>())).Returns(new MemberRead());

//        // Act
//        var result = await memberController.GetMemberById(Guid.NewGuid());

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.IsType<MemberRead>(okResult.Value);
//    }

//    [Fact]
//    public async Task GetMemberById_ReturnsNotFound_WhenMemberDoesNotExist()
//    {
//        // Arrange
//        mockMemberService.Setup(service => service.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Member)null);

//        // Act
//        var result = await memberController.GetMemberById(Guid.NewGuid());

//        // Assert
//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task CreateNewMemberAsync_ReturnsCreatedAtActionResult()
//    {
//        // Arrange
//        var memberToAdd = new MemberToAdd();
//        var member = new Member();
//        mockMapper.Setup(mapper => mapper.Map<Member>(It.IsAny<MemberToAdd>())).Returns(member);
//        mockMemberService.Setup(service => service.CreateMember(It.IsAny<Member>()));

//        // Act
//        var result = await memberController.CreateNewMemberAsync(memberToAdd);

//        // Assert
//        var createdAtActionResult = Assert.IsType<CreatedAtActionResult>(result);
//        Assert.Equal(nameof(MemberController.GetMemberById), createdAtActionResult.ActionName);
//    }

//    [Fact]
//    public async Task UpdateMemberAsync_ReturnsNoContentResult_WhenMemberIsUpdated()
//    {
//        // Arrange
//        var id = Guid.NewGuid();
//        var memberUpdate = new MemberUpdateDto { Id = id };
//        var member = new Member { Id = id, FirstName = "John", LastName = "Doe", Email = "john@mail.com" };
//        mockMapper.Setup(mapper => mapper.Map<Member>(It.IsAny<MemberUpdateDto>())).Returns(member);
//        mockMemberService.Setup(service => service.UpdateMember(It.IsAny<Member>()));
//        mockMemberService.Setup(x => x.GetMemberByIdAsync(It.IsAny<Guid>())).ReturnsAsync(member);

//        // Act
//        var result = await memberController.UpdateMemberAsync(memberUpdate.Id, memberUpdate);

//        // Assert
//        Assert.IsType<NoContentResult>(result);
//    }
//}
