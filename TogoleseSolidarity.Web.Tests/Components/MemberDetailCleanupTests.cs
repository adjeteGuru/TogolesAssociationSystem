using Bunit;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class MemberDetailCleanupTests : TestContext
{
    private readonly Mock<IMemberService> _memberServiceMock;
    private readonly Mock<IAlertService> _alertServiceMock;

    public MemberDetailCleanupTests()
    {
        _memberServiceMock = new Mock<IMemberService>();
        _alertServiceMock = new Mock<IAlertService>();

        Services.AddSingleton(_memberServiceMock.Object);
        Services.AddSingleton(_alertServiceMock.Object);
        
        // Add other required services
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task OnInitialized_WhenMemberHasUnpaidMemberships_CallsCleanupService()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var member = new MemberRead
        {
            Id = memberId,
            FirstName = "John",
            LastName = "Doe",
            Memberships = new List<ContributionReadDto?>
            {
                new ContributionReadDto
                {
                    Id = Guid.NewGuid(),
                    MemberId = memberId,
                    PaymentStatus = PaymentStatus.Unpaid,
                    Amount = 25
                }
            }
        };

        _memberServiceMock
            .Setup(x => x.GetMemberByIdAsync(memberId))
            .ReturnsAsync(member);

        _memberServiceMock
            .Setup(x => x.CleanupUnpaidMembershipsAsync(memberId))
            .ReturnsAsync(1);

        // Act
        var component = RenderComponent<MemberDetail>(parameters => parameters
            .Add(p => p.Id, memberId));

        await Task.Delay(100); // Allow async operations to complete

        // Assert
        _memberServiceMock.Verify(
            x => x.CleanupUnpaidMembershipsAsync(memberId),
            Times.Once);
    }

    [Fact]
    public async Task CleanupButton_WhenClicked_InvokesCleanupService()
    {
        // Arrange
        var memberId = Guid.NewGuid();
        var expectedRemovedCount = 2;

        _memberServiceMock
            .Setup(x => x.CleanupUnpaidMembershipsAsync(memberId))
            .ReturnsAsync(expectedRemovedCount);

        var component = RenderComponent<MemberDetail>(parameters => parameters
            .Add(p => p.Id, memberId));

        // Act
        var cleanupButton = component.Find("button#cleanup-unpaid");
        cleanupButton.Click();

        await Task.Delay(100);

        // Assert
        _memberServiceMock.Verify(
            x => x.CleanupUnpaidMembershipsAsync(memberId),
            Times.Once);

        _alertServiceMock.Verify(
            x => x.ShowAlert(It.Is<string>(msg => msg.Contains("2") && msg.Contains("removed"))),
            Times.Once);
    }
}