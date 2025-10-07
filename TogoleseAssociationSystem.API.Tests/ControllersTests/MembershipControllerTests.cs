//using Xunit;
//using Moq;
//using Microsoft.Extensions.Logging;
//using AutoMapper;
//using Microsoft.AspNetCore.Mvc;
//using System;
//using System.Collections.Generic;
//using System.Threading.Tasks;
//using TogoleseSolidarity.API.Controllers;
//using TogoleseSolidarity.Application.DTOs;
//using TogoleseSolidarity.Domain.Interfaces;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.Application.Services;
//using Microsoft.Extensions.Options;
//using TogoleseSolidarity.Application.Configurations;

//namespace TogoleseSolidarity.API.Tests.ControllersTests;

//public class MembershipControllerTests
//{
//    private readonly Mock<IMemberService> _memberServiceMock;
//    private readonly Mock<IMapper> _mapperMock;
//    private readonly Mock<IStripePaymentService> _stripePaymentService;
//    private readonly Mock<ILogger<MembershipController>> _loggerMock;
//    private readonly MembershipController _controller;
//    private readonly IOptionsSnapshot<StripeSettings> _stripeSettings;

//    public MembershipControllerTests()
//    {
//        _memberServiceMock = new Mock<IMemberService>();
//        _mapperMock = new Mock<IMapper>();
//        _loggerMock = new Mock<ILogger<MembershipController>>();
//        _controller = new MembershipController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object, _stripePaymentService.Object, _stripeSettings);
//    }

//    [Fact]
//    public async Task GetMembershipById_ReturnsOk_WhenMembershipExists()
//    {
//        var id = Guid.NewGuid();
//        var membership = new MembershipContribution();
//        var membershipDto = new MembershipContributionReadDto { Id = id };

//        _memberServiceMock.Setup(s => s.GetMembershipByIdAsync(id)).ReturnsAsync(membership);
//        _mapperMock.Setup(m => m.Map<MembershipContributionReadDto>(membership)).Returns(membershipDto);

//        var result = await _controller.GetMembershipById(id);

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.Equal(membershipDto, okResult.Value);
//    }

//    [Fact]
//    public async Task GetMembershipById_ReturnsNotFound_WhenMembershipDoesNotExist()
//    {
//        var id = Guid.NewGuid();
//        _memberServiceMock.Setup(s => s.GetMembershipByIdAsync(id)).ReturnsAsync((MembershipContribution)null);

//        var result = await _controller.GetMembershipById(id);

//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task GetMembershipById_ReturnsServerError_OnException()
//    {
//        var id = Guid.NewGuid();
//        _memberServiceMock.Setup(s => s.GetMembershipByIdAsync(id)).ThrowsAsync(new Exception());

//        var result = await _controller.GetMembershipById(id);

//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ReturnsCreated_WhenMemberExists()
//    {
//        var membershipToAdd = new MembershipContributionToAdd
//        {
//            MemberFirstName = "John",
//            MemberLastName = "Doe"
//        };
//        var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
//        var membership = new MembershipContribution() { Id = Guid.NewGuid(), MemberId = member.Id };

//        // Simulate ConvertToDto methods
//        var memberToFetch = new MemberToAdd { FirstName = "John", LastName = "Doe" };
//        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);

//        // Simulate extension method ConvertToDto
//        // You may need to adjust this if ConvertToDto is not static
//        // For now, assume it returns a MembershipContribution
//        // If not, use a helper or mock extension

//        _memberServiceMock.Setup(s => s.CreateMembership(It.IsAny<MembershipContribution>())).Returns(Task.CompletedTask);

//        var result = await _controller.CreateMembershipAsync(membershipToAdd);

//        var createdResult = Assert.IsType<CreatedAtActionResult>(result);
//        Assert.Equal(nameof(_controller.GetMembershipById), createdResult.ActionName);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ReturnsNotFound_WhenMemberDoesNotExist()
//    {
//        var membershipToAdd = new MembershipContributionToAdd
//        {
//            MemberFirstName = "Jane",
//            MemberLastName = "Smith"
//        };
//        var memberToFetch = new MemberToAdd { FirstName = "Jane", LastName = "Smith" };
//        _memberServiceMock.Setup(s => s.RetrieveMember("Jane", "Smith")).ReturnsAsync((Member)null);

//        var result = await _controller.CreateMembershipAsync(membershipToAdd);

//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task CreateMembershipAsync_ReturnsServerError_OnException()
//    {
//        var membershipToAdd = new MembershipContributionToAdd
//        {
//            MemberFirstName = "Error",
//            MemberLastName = ("test")
//        };
//        _memberServiceMock.Setup(s => s.RetrieveMember(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception());

//        var result = await _controller.CreateMembershipAsync(membershipToAdd);

//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsOk_WhenMembershipsExist()
//    {
//        var memberships = new List<MembershipContribution> { new MembershipContribution() { Id = Guid.NewGuid() } };
//        var membershipsDtos = new List<MembershipContributionReadDto> { new MembershipContributionReadDto { Id = memberships[0].Id } };

//        _memberServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(memberships);
//        _mapperMock.Setup(m => m.Map<IEnumerable<MembershipContributionReadDto>>(memberships)).Returns(membershipsDtos);

//        var result = await _controller.GetAllMembershipsAsync();

//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.Equal(membershipsDtos, okResult.Value);
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsNotFound_WhenNoMembershipsExist()
//    {
//        _memberServiceMock.Setup(s => s.GetContributionsAsync()).ReturnsAsync(new List<MembershipContribution>());

//        var result = await _controller.GetAllMembershipsAsync();

//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task GetAllMembershipsAsync_ReturnsServerError_OnException()
//    {
//        _memberServiceMock.Setup(s => s.GetContributionsAsync()).ThrowsAsync(new Exception("test"));

//        var result = await _controller.GetAllMembershipsAsync();

//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }
//}
