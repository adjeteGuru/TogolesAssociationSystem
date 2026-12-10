//using AngleSharp.Dom;
//using Bunit;
//using Microsoft.Extensions.DependencyInjection;
//using Moq;
//using System.Security.Claims;
//using TogoleseSolidarity.Core.DTOs;
//using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
//using TogoleseSolidarity.Web.Pages;
//using Xunit;

//namespace TogoleseSolidarity.Web.Tests.Components;

//public class TestCleanupComponentTests : BunitContext
//{
//    private readonly Mock<IMemberService> _memberServiceMock;
//    private readonly Mock<IMembershipService> _membershipServiceMock = new();
//    private readonly Mock<ICampaignService> _campaignServiceMock = new();
//    private readonly Mock<IAlertService> _alertServiceMock;
//    private readonly TestAuthorizationContext _authContext;

//    public TestCleanupComponentTests()
//    {
//        _memberServiceMock = new Mock<IMemberService>();
//        _alertServiceMock = new Mock<IAlertService>();

//        Services.AddSingleton(_memberServiceMock.Object);
//        Services.AddSingleton(_membershipServiceMock.Object);
//        Services.AddSingleton(_campaignServiceMock.Object);
//        Services.AddSingleton(_alertServiceMock.Object);

//        // Add authorization services
//        _authContext = this.AddTestAuthorization();

//        // Add other required services
//        JSInterop.Mode = JSRuntimeMode.Loose;
//    }

//    [Fact]
//    public async Task OnInitialized_WhenMemberHasUnpaidMemberships_CallsCleanupService()
//    {
//        // Arrange
//        Guid memberId = Guid.NewGuid();

//        // Set up authentication with member_id claim
//        _authContext.SetAuthorized("Test User");
//        _authContext.SetClaims(new Claim("member_id", memberId.ToString()));

//        MemberRead member = new MemberRead
//        {
//            Id = memberId,
//            FirstName = "John",
//            LastName = "Doe",
//            Memberships = new List<ContributionReadDto?>
//            {
//                new ContributionReadDto
//                {
//                    Id = Guid.NewGuid(),
//                    MemberId = memberId,
//                    PaymentStatus = PaymentStatus.Unpaid,
//                    Amount = 25
//                }
//            }
//        };

//        _memberServiceMock
//            .Setup(x => x.GetMemberByIdAsync(memberId, It.IsAny<int>(), It.IsAny<int>()))
//            .ReturnsAsync(member);

//        _memberServiceMock
//            .Setup(x => x.IsMemberRegistrationComplete(It.IsAny<Guid?>()))
//            .ReturnsAsync((true, member));

//        _membershipServiceMock
//            .Setup(x => x.CleanupUnpaidMembershipsAsync(memberId))
//            .ReturnsAsync(1);

//        // Act
//        IRenderedComponent<MemberDetailComponent> component = Render<MemberDetailComponent>(parameters => parameters
//            .Add(p => p.Id, memberId));

//        await Task.Delay(100); // Allow async operations to complete

//        // Assert
//        _membershipServiceMock.Verify(
//            x => x.CleanupUnpaidMembershipsAsync(memberId),
//            Times.Once);
//    }

//    [Fact]
//    public async Task CleanupButton_WhenClicked_InvokesCleanupService()
//    {
//        // Arrange
//        Guid memberId = Guid.NewGuid();
//        int expectedRemovedCount = 2;

//        // Set up authentication with member_id claim
//        _authContext.SetAuthorized("Test User");
//        _authContext.SetClaims(new Claim("member_id", memberId.ToString()));

//        MemberRead member = new MemberRead
//        {
//            Id = memberId,
//            FirstName = "Jane",
//            LastName = "Smith",
//            Memberships = new List<ContributionReadDto?>()
//        };

//        _memberServiceMock
//            .Setup(x => x.GetMemberByIdAsync(memberId, It.IsAny<int>(), It.IsAny<int>()))
//            .ReturnsAsync(member);

//        _memberServiceMock
//            .Setup(x => x.IsMemberRegistrationComplete(It.IsAny<Guid?>()))
//            .ReturnsAsync((true, member));

//        _membershipServiceMock
//            .Setup(x => x.CleanupUnpaidMembershipsAsync(memberId))
//            .ReturnsAsync(expectedRemovedCount);

//        //var component = RenderComponent<TestCleanup>(parameters => parameters
//        //    .Add(p => p.Id, memberId));

//        IRenderedComponent<TestCleanup> component = RenderComponent<TestCleanup>();

//        // Set the testMemberId field by simulating user input
//        IElement memberIdInput = component.Find("input#memberId");
//        memberIdInput.Change(memberId.ToString());

//        // Act
//        IElement cleanupButton = component.Find("button#cleanup-unpaid");
//        cleanupButton.Click();

//        await Task.Delay(100);

//        // Assert       
//        _membershipServiceMock.Verify(
//            x => x.CleanupUnpaidMembershipsAsync(memberId),
//            Times.AtLeastOnce);

//        // Verify the result message is displayed in the component
//        IElement resultAlert = component.Find("div.alert");
//        Assert.Contains("2", resultAlert.TextContent);
//        Assert.Contains("removed", resultAlert.TextContent);
//    }
//}