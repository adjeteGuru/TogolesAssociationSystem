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
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            ClaimToAdd claimToAdd = new ClaimToAdd { MemberFirstName = "", MemberLastName = null };

            IActionResult result = await controller.MakeAClaimAsync(claimToAdd);

            // Only assert the result type since BadRequestResult has no body
            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsNotFound_WhenMemberNotFound()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            ClaimToAdd claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync((Member?)null);

            IActionResult result = await controller.MakeAClaimAsync(claimToAdd);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsOk_WhenClaimIsCreated()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            ClaimToAdd claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };
            Member member = new Member { Id = Guid.NewGuid(), FirstName = "John", LastName = "Doe" };
            Claim claim = new Claim { Id = Guid.NewGuid(), Name = "Test", MemberId = member.Id };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ReturnsAsync(member);
            _claimServiceMock.Setup(s => s.CreateClaimAsync(It.IsAny<Claim>())).Returns(Task.CompletedTask);

            // Simulate ConvertToDto methods if needed
            // For this test, assume they work as expected

            IActionResult result = await controller.MakeAClaimAsync(claimToAdd);

            Assert.IsType<OkObjectResult>(result);
        }

        [Fact]
        public async Task MakeAClaimAsync_ReturnsInternalServerError_OnException()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            ClaimToAdd claimToAdd = new ClaimToAdd { MemberFirstName = "John", MemberLastName = "Doe" };

            _memberServiceMock.Setup(s => s.RetrieveMember("John", "Doe")).ThrowsAsync(new Exception("Test exception"));

            IActionResult result = await controller.MakeAClaimAsync(claimToAdd);

            ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsNotFound_WhenClaimNotFound()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            Guid claimId = Guid.NewGuid();

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync((Claim?)null);

            IActionResult result = await controller.GetClaimByIdAsync(claimId);

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsOk_WhenClaimFound()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            Guid claimId = Guid.NewGuid();
            Claim claim = new Claim { Id = claimId, Name = "Test", MemberId = Guid.NewGuid() };

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ReturnsAsync(claim);

            IActionResult result = await controller.GetClaimByIdAsync(claimId);

            OkObjectResult okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(claim, okResult.Value);
        }

        [Fact]
        public async Task GetClaimByIdAsync_ReturnsInternalServerError_OnException()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            Guid claimId = Guid.NewGuid();

            _claimServiceMock.Setup(s => s.GetClaimByIdAsync(claimId)).ThrowsAsync(new Exception("Test exception"));

            IActionResult result = await controller.GetClaimByIdAsync(claimId);

            ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsNotFound_WhenNoClaimsExist()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync((IEnumerable<Claim>?)null);

            IActionResult result = await controller.GetAllClaimsAsync();

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsNotFound_WhenClaimsListIsEmpty()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync(new List<Claim>());

            IActionResult result = await controller.GetAllClaimsAsync();

            Assert.IsType<NotFoundResult>(result);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsOk_WhenClaimsExist()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            List<Claim> claims = new List<Claim> { new Claim { Id = Guid.NewGuid(), Name = "Test", MemberId = Guid.NewGuid() } };
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ReturnsAsync(claims);

            IActionResult result = await controller.GetAllClaimsAsync();

            OkObjectResult okResult = Assert.IsType<OkObjectResult>(result);
            Assert.Equal(claims, okResult.Value);
        }

        [Fact]
        public async Task GetAllClaimsAsync_ReturnsInternalServerError_OnException()
        {
            ClaimController controller = new ClaimController(_memberServiceMock.Object, _claimServiceMock.Object, _loggerMock.Object);
            _claimServiceMock.Setup(s => s.GetClaimsAsync()).ThrowsAsync(new Exception("Test exception"));

            IActionResult result = await controller.GetAllClaimsAsync();

            ObjectResult objectResult = Assert.IsType<ObjectResult>(result);
            Assert.Equal(StatusCodes.Status500InternalServerError, objectResult.StatusCode);
        }
    }
}
