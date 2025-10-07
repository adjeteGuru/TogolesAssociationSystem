//using System;
//using System.Threading.Tasks;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.Extensions.Logging;
//using Moq;
//using TogoleseSolidarity.API.Controllers;
//using TogoleseSolidarity.Application.DTOs;
//using TogoleseSolidarity.Domain.Entities;
//using TogoleseSolidarity.Domain.Interfaces;
//using Xunit;

//namespace TogoleseSolidarity.API.Tests.ControllersTests;
//public class ClaimControllerTests
//{
//    private readonly Mock<IMemberService> _memberServiceMock;
//    private readonly Mock<ILogger<ClaimController>> _loggerMock;
//    private readonly Mock<AutoMapper.IMapper> _mapperMock;

//    public ClaimControllerTests()
//    {
//        _memberServiceMock = new Mock<IMemberService>();
//        _loggerMock = new Mock<ILogger<ClaimController>>();
//        _mapperMock = new Mock<AutoMapper.IMapper>();
//    }

//    [Fact]
//    public async Task MakeAClaimAsync_ReturnsBadRequest_WhenFirstNameOrLastNameIsMissing()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimToAdd = new ClaimToAdd { MemberFirstName = "", MemberLastName = null };

//        // Act
//        var result = await controller.MakeAClaimAsync(claimToAdd);

//        // Assert
//        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
//        Assert.Equal("First name and last name are required.", badRequestResult.Value);
//    }

//    [Fact]
//    public async Task MakeAClaimAsync_ReturnsNotFound_WhenMemberNotFound()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

//        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync((Member)null);

//        // Act
//        var result = await controller.MakeAClaimAsync(claimToAdd);

//        // Assert
//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task MakeAClaimAsync_ReturnsOk_WhenClaimIsCreated()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };
//        var member = new MemberRead { FirstName = "John", LastName = "Doe", Id = Guid.NewGuid() };

//        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(new Member());
//        _memberServiceMock.Setup(s => s.CreateClaimAsync(It.IsAny<Claim>()));

//        // Act
//        var result = await controller.MakeAClaimAsync(claimToAdd);

//        // Assert
//        Assert.IsType<OkObjectResult>(result);
//    }

//    [Fact]
//    public async Task MakeAClaimAsync_ReturnsInternalServerError_OnException()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

//        _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ThrowsAsync(new Exception("Test exception"));

//        // Act
//        var result = await controller.MakeAClaimAsync(claimToAdd);

//        // Assert
//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsNotFound_WhenClaimNotFound()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimId = Guid.NewGuid();

//        _memberServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync((Claim)null);

//        // Act
//        var result = await controller.GetClaimByIdAsync(claimId);

//        // Assert
//        Assert.IsType<NotFoundResult>(result);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsOk_WhenClaimFound()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimId = Guid.NewGuid();
//        var claim = new Claim() { Id = claimId };

//        _memberServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync(claim);

//        // Act
//        var result = await controller.GetClaimByIdAsync(claimId);

//        // Assert
//        var okResult = Assert.IsType<OkObjectResult>(result);
//        Assert.Equal(claim, okResult.Value);
//    }

//    [Fact]
//    public async Task GetClaimByIdAsync_ReturnsInternalServerError_OnException()
//    {
//        // Arrange
//        var controller = new ClaimController(_memberServiceMock.Object, _mapperMock.Object, _loggerMock.Object);
//        var claimId = Guid.NewGuid();

//        _memberServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ThrowsAsync(new Exception("Test exception"));

//        // Act
//        var result = await controller.GetClaimByIdAsync(claimId);

//        // Assert
//        var objectResult = Assert.IsType<ObjectResult>(result);
//        Assert.Equal(500, objectResult.StatusCode);
//    }
//}
