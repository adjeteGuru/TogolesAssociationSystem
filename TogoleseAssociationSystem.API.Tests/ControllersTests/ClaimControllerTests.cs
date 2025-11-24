using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TogoleseSolidarity.API.Controllers;
using TogoleseSolidarity.Application.DTOs;
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using Xunit;

namespace TogoleseSolidarity.API.Tests.ControllersTests
{
    public class ClaimControllerTests
    {
        private readonly Mock<IMemberService> _memberServiceMock;
        private readonly Mock<IClaimService> _claimServiceMock;
        private readonly Mock<ILogger<ClaimController>> _loggerMock;

        public ClaimControllerTests()
        {
            _memberServiceMock = new Mock<IMemberService>();
            _claimServiceMock = new Mock<IClaimService>();
            _loggerMock = new Mock<ILogger<ClaimController>>();
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsBadRequest_WhenFirstNameOrLastNameIsMissing()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimToAdd = new ClaimToAdd { MemberFirstName = "", MemberLastName = null };

            var result = await controller.MakeAClaimAsync(claimToAdd);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal("First name and last name are required.", badRequestResult.Value);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsNotFound_WhenMemberNotFound()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync((Member?)null);

            var result = await controller.MakeAClaimAsync(claimToAdd);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsOk_WhenClaimIsCreated()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };
            var member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
            var claim = new Claim { Id = Guid.NewGuid(), Name = "Test", MemberId = member.Id };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
            _claimServiceMock.Setup(s => s.CreateClaimAsync(It.IsAny<Claim>())).Returns(Task.CompletedTask);

            // Simulate ConvertToDto methods if needed
            // For this test, assume they work as expected

            var result = await controller.MakeAClaimAsync(claimToAdd);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsInternalServerError_OnException()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ThrowsAsync(new Exception("Test exception"));

            var result = await controller.MakeAClaimAsync(claimToAdd);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsNotFound_WhenClaimNotFound()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimId = Guid.NewGuid();

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync((Claim?)null);

            var result = await controller.GetClaimByIdAsync(claimId);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsOk_WhenClaimFound()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimId = Guid.NewGuid();
            var claim = new Claim { Id = claimId, Name = "Test", MemberId = Guid.NewGuid() };

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync(claim);

            var result = await controller.GetClaimByIdAsync(claimId);

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(claim, okResult.Value);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsInternalServerError_OnException()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claimId = Guid.NewGuid();

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ThrowsAsync(new Exception("Test exception"));

            var result = await controller.GetClaimByIdAsync(claimId);

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsNotFound_WhenNoClaimsExist()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync((IEnumerable<Claim>?)null);

            var result = await controller.GetAllClaimsAsync();

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsNotFound_WhenClaimsListIsEmpty()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

            var result = await controller.GetAllClaimsAsync();

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsOk_WhenClaimsExist()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            var claims = new List<Claim> { new Claim { Id = Guid.NewGuid(), Name = "Test", MemberId = Guid.NewGuid() } };
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync(claims);

            var result = await controller.GetAllClaimsAsync();

            var okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(claims, okResult.Value);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsInternalServerError_OnException()
        {
            var controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ThrowsAsync(new Exception("Test exception"));

            var result = await controller.GetAllClaimsAsync();

            var objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }
    }
}
