using TogoleseSolidarity.APP.Pages;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Models;

namespace TogoleseSolidarity.APP.Tests
{
    public class ClaimItemComponentTests
    {
        [Fact]
        public void ClaimItemComponent_Parameter_IsSetCorrectly()
        {
            // Arrange
            var claim = new ClaimReadDto
            {
                Id = Guid.NewGuid(),
                Name = "Test Claim",
                Description = "Test Description",
                MemberId = Guid.NewGuid(),
                MemberName = "John Doe",
                ClaimType = ClaimType.Death,
                NextOfKinName = "Jane Doe",
                NextOfKinContact = "123456789",
                ClaimDate = DateTime.UtcNow
            };

            var component = new ClaimItemComponent
            {
                Claim = claim
            };

            // Assert
            Assert.Equal(claim, component.Claim);
            Assert.Equal("Test Claim", component.Claim.Name);
            Assert.Equal(ClaimType.Death, component.Claim.ClaimType);
        }

        [Fact]
        public void ClaimItemComponent_Parameter_CanBeNull()
        {
            // Arrange
            var component = new ClaimItemComponent
            {
                Claim = null
            };

            // Assert
            Assert.Null(component.Claim);
        }
    }
}
