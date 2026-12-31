using AutoFixture;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class MemberDetailPageTests : BunitContext
{
    private readonly Mock<IMemberService> _memberServiceMock = new();
    private readonly Mock<IMembershipService> _membershipServiceMock = new();
    private readonly Mock<IAlertService> _alertServiceMock = new();
    private readonly Mock<ITokenStore> _tokenStoreMock = new();
    private readonly Mock<ILogger<CustomAuthStateProvider>> _mockLogger = new();
    private readonly Mock<AuthenticationStateProvider> _authProviderMock = new();
    private readonly Fixture _fixture = new();
    private readonly string secretKey = "8e97b7a9c4a3a42dc4e220be59d1d953e1cf13f4d6aa557334ce87c2b1812ed5";

    public MemberDetailPageTests()
    {
        // Register default mocks in the test DI so components can resolve their dependencies
        Services.AddSingleton(_memberServiceMock.Object);
        Services.AddSingleton(_membershipServiceMock.Object);
        Services.AddSingleton(_alertServiceMock.Object);
        // Ensure tests use Bunit's navigation manager so NavigateTo doesn't open a real browser
        Services.AddSingleton<NavigationManager>(sp => sp.GetRequiredService<BunitNavigationManager>());
    }


    [Fact]
    public void MemberDetail_Should_Not_Redirect_When_User_Is_Authenticated()
    {
        _authProviderMock.Setup(a => a.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(
                new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                new Claim("sub", Guid.NewGuid().ToString())
                }, "jwt"))));

        Services.AddSingleton(_authProviderMock.Object);

        BunitNavigationManager navMan = Services.GetRequiredService<BunitNavigationManager>();

        _memberServiceMock
            .Setup(m => m.IsMemberRegistrationComplete(It.IsAny<Guid?>()))
            .ReturnsAsync((true, new MemberRead { Id = Guid.NewGuid() }));

        _membershipServiceMock
            .Setup(m => m.CleanupUnpaidMembershipsAsync(It.IsAny<Guid>()))
            .ReturnsAsync(0);

        // Act
        IRenderedComponent<MemberDetailComponent> component = Render<MemberDetailComponent>(parameters =>
            parameters.Add(p => p.Id, Guid.NewGuid()));

        // Assert
        Assert.DoesNotContain("/login", navMan.Uri);
    }

    [Fact]
    public void MemberDetail_Should_Redirect_When_User_Is_Not_Authenticated()
    {
        _authProviderMock
            .Setup(a => a.GetAuthenticationStateAsync())
            .ReturnsAsync(
                new AuthenticationState(
                    new ClaimsPrincipal(
                        new ClaimsIdentity())));

        Services.AddSingleton(
            _authProviderMock.Object);

        BunitNavigationManager navMan =
            Services.GetRequiredService<BunitNavigationManager>();

        Render<MemberDetailComponent>();

        Assert.Contains("/login", navMan.Uri);
    }

    [Fact]
    public void MemberDetail_ResolvesCurrentMemberBeforeLoadingProfile()
    {
        var memberId = Guid.NewGuid();
        var member = CompleteMember(memberId);
        var profile = new TaskCompletionSource<(MemberRead?, HttpStatusCode)>();
        _authProviderMock.Setup(provider => provider.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(new ClaimsPrincipal(
                new ClaimsIdentity([new Claim("sub", memberId.ToString())], "test"))));
        Services.AddSingleton(_authProviderMock.Object);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() => profile.Task);

        var component = Render<MemberDetailComponent>(parameters => parameters.Add(p => p.Id, memberId));
        component.Render(parameters => parameters.Add(p => p.Id, Guid.Empty));
        _memberServiceMock.Verify(service => service.GetMemberProfileAsync(Guid.Empty, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        profile.SetResult((member, HttpStatusCode.OK));

        component.WaitForAssertion(() =>
            Assert.Equal(memberId, component.Instance.Member?.Id));
        Assert.DoesNotContain("/notfound", Services.GetRequiredService<BunitNavigationManager>().Uri);
    }

    [Fact]
    public void MemberDetail_NavigationDuringLoadDisplaysLatestMember()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var firstLoad = new TaskCompletionSource<(MemberRead?, HttpStatusCode)>();
        _authProviderMock.Setup(provider => provider.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(new ClaimsPrincipal(
                new ClaimsIdentity([new Claim("sub", firstId.ToString())], "test"))));
        Services.AddSingleton(_authProviderMock.Object);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(firstId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() => firstLoad.Task);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(secondId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompleteMember(secondId), HttpStatusCode.OK));

        var component = Render<MemberDetailComponent>(parameters => parameters.Add(p => p.Id, firstId));
        component.Render(parameters => parameters.Add(p => p.Id, secondId));
        firstLoad.SetResult((CompleteMember(firstId), HttpStatusCode.OK));

        component.WaitForAssertion(() => Assert.Equal(secondId, component.Instance.Member?.Id));
    }

    [Fact]
    public void MemberDetail_HidesPreviousProfileWhileAnotherLoads()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var secondLoad = new TaskCompletionSource<(MemberRead?, HttpStatusCode)>();
        SetAuthenticated(firstId);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(firstId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompleteMember(firstId), HttpStatusCode.OK));
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(secondId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(() => secondLoad.Task);

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, firstId));
        page.WaitForAssertion(() => Assert.Contains("Test Member", page.Markup));
        page.Render(parameters => parameters.Add(p => p.Id, secondId));
        Assert.DoesNotContain("Test Member", page.Markup);
        Assert.Empty(page.FindAll("button.btn-success"));
        secondLoad.SetResult((CompleteMember(secondId), HttpStatusCode.OK));
        page.WaitForAssertion(() => Assert.Equal(secondId, page.Instance.Member?.Id));
    }

    [Fact]
    public void MemberDetail_CancelsPreviousLoadBeforeOpeningAnotherProfile()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        SetAuthenticated(firstId);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(firstId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .Returns(async (Guid id, int page, int size, CancellationToken token) =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
                return (CompleteMember(id), HttpStatusCode.OK);
            });
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(secondId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompleteMember(secondId), HttpStatusCode.OK));

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, firstId));
        page.Render(parameters => parameters.Add(p => p.Id, secondId));
        page.WaitForAssertion(() => Assert.Equal(secondId, page.Instance.Member?.Id));
    }

    [Fact]
    public void MemberDetail_OffersRetryWhenProfileCannotBeLoaded()
    {
        var memberId = Guid.NewGuid();
        SetAuthenticated(memberId);
        _memberServiceMock.SetupSequence(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Temporary failure"))
            .ReturnsAsync((CompleteMember(memberId), HttpStatusCode.OK));

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));
        page.WaitForAssertion(() => Assert.Contains("could not be loaded", page.Markup));
        Assert.DoesNotContain("Loading member details", page.Markup);
        page.Find("button.btn-outline-danger").Click();
        page.WaitForAssertion(() => Assert.Contains("Test Member", page.Markup));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "Sign in again")]
    [InlineData(HttpStatusCode.Forbidden, "do not have permission")]
    [InlineData(HttpStatusCode.NotFound, "was not found")]
    public void MemberDetail_ShowsAnActionableMessageWithoutRetryForUnavailableProfile(HttpStatusCode status, string message)
    {
        var memberId = Guid.NewGuid();
        SetAuthenticated(memberId);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, status));

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));

        Assert.Contains(message, page.Find("[role='alert']").TextContent);
        Assert.DoesNotContain("Try again", page.Markup);
        Assert.DoesNotContain("Loading member details", page.Markup);
        Assert.Empty(page.FindAll("button.btn-success"));
    }

    [Fact]
    public async Task MemberDetail_RejectsConcurrentUpdatesAndDoesNotClaimSuccessOnFailure()
    {
        var memberId = Guid.NewGuid();
        var pendingUpdate = new TaskCompletionSource<HttpStatusCode>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetAuthenticated(memberId);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompleteMember(memberId), HttpStatusCode.OK));
        _memberServiceMock.Setup(service => service.UpdateMemberDetails(It.IsAny<MemberUpdateDto>()))
            .Returns(pendingUpdate.Task);

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));
        page.WaitForAssertion(() => Assert.Contains("Test Member", page.Markup));
        var click = page.Find("button.btn-success").ClickAsync(new());
        page.WaitForAssertion(() => Assert.True(page.Find("button.btn-success").HasAttribute("disabled")));
        var update = typeof(MemberDetailComponent).GetMethod("UpdateMemberDetails", BindingFlags.Instance | BindingFlags.NonPublic)!;
        await page.InvokeAsync(() => (Task)update.Invoke(page.Instance, [page.Instance.Member!])!);
        _memberServiceMock.Verify(service => service.UpdateMemberDetails(It.IsAny<MemberUpdateDto>()), Times.Once);

        pendingUpdate.SetException(new HttpRequestException("Network error"));
        await click;
        _alertServiceMock.Verify(service => service.ShowAlert(It.Is<string>(message => message.Contains("updated successfully"))), Times.Never);
        Assert.Contains("could not be confirmed", page.Find("[role='alert']").TextContent);
        Assert.False(page.Find("button.btn-success").HasAttribute("disabled"));
    }

    [Fact]
    public void MemberDetail_UpdateConflictShowsRecoveryStepsAndKeepsEdits()
    {
        var memberId = Guid.NewGuid();
        SetAuthenticated(memberId);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CompleteMember(memberId), HttpStatusCode.OK));
        _memberServiceMock.Setup(service => service.UpdateMemberDetails(It.IsAny<MemberUpdateDto>()))
            .ReturnsAsync(HttpStatusCode.Conflict);

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));
        page.Find("#City").Change("Edited city");
        page.Find("button.btn-success").Click();

        Assert.Contains("Refresh the profile", page.Find("[role='alert']").TextContent);
        Assert.Equal("Edited city", page.Find("#City").GetAttribute("value"));
        _memberServiceMock.Verify(service => service.GetMemberProfileAsync(memberId, 1, 20, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MemberDetail_DoesNotShowPreviousMembersTemporaryPasswordAfterNavigation()
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var pendingReset = new TaskCompletionSource<AdminTemporaryPasswordResetResponse?>(TaskCreationOptions.RunContinuationsAsynchronously);
        SetAuthenticated(firstId, isAdmin: true);
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, int page, int size, CancellationToken token) => (CompleteMember(id), HttpStatusCode.OK));
        _memberServiceMock.Setup(service => service.IssueTemporaryPasswordResetAsync(firstId)).Returns(pendingReset.Task);
        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, firstId));
        page.WaitForAssertion(() => Assert.Contains("Issue temporary password", page.Markup));
        page.FindAll("button").Single(button => button.TextContent.Contains("Issue temporary password")).Click();
        var confirm = page.FindAll("button").Single(button => button.TextContent.Contains("Confirm reset")).ClickAsync(new());
        page.Render(parameters => parameters.Add(p => p.Id, secondId));
        page.WaitForAssertion(() => Assert.Equal(secondId, page.Instance.Member?.Id));

        pendingReset.SetResult(new AdminTemporaryPasswordResetResponse { TemporaryPassword = "synthetic-password" });
        await confirm;
        Assert.DoesNotContain("synthetic-password", page.Markup);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("  ", true)]
    [InlineData("07000000000", false)]
    public void MemberDetail_WarnsWhenSharingIsOnWithoutTelephone(string? telephone, bool expectWarning)
    {
        var memberId = Guid.NewGuid();
        SetAuthenticated(memberId);
        var member = CompleteMember(memberId);
        member.Telephone = telephone;
        member.SharesNextOfKinContact = true;
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((member, HttpStatusCode.OK));

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));
        page.WaitForAssertion(() => Assert.Contains("Test Member", page.Markup));

        Assert.Equal(expectWarning, page.FindAll("#kin-sharing-no-phone").Count == 1);
    }

    [Theory]
    [InlineData(false, "btn-primary", "Share my next-of-kin contact details")]
    [InlineData(true, "btn-danger", "Stop sharing my next-of-kin contact details")]
    public void MemberDetail_KinSharingButtonReflectsCurrentState(bool sharing, string expectedClass, string expectedText)
    {
        var memberId = Guid.NewGuid();
        SetAuthenticated(memberId);
        var member = CompleteMember(memberId);
        member.SharesNextOfKinContact = sharing;
        _memberServiceMock.Setup(service => service.GetMemberProfileAsync(memberId, It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((member, HttpStatusCode.OK));

        var page = Render<MemberDetail>(parameters => parameters.Add(p => p.Id, memberId));
        page.WaitForAssertion(() => Assert.Contains("Test Member", page.Markup));

        var button = page.Find("#kin-sharing-toggle");
        Assert.Contains(expectedClass, button.ClassList);
        Assert.Equal(expectedText, button.TextContent.Trim());
    }

    private void SetAuthenticated(Guid memberId, bool isAdmin = false)
    {
        _authProviderMock.Setup(provider => provider.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(new ClaimsPrincipal(
                new ClaimsIdentity([new Claim("sub", memberId.ToString()), new Claim("isAdmin", isAdmin.ToString())], "test"))));
        Services.AddSingleton(_authProviderMock.Object);
    }

    private static MemberRead CompleteMember(Guid id) => new()
    {
        Id = id, Title = "Mr", FirstName = "Test", LastName = "Member", Telephone = "07000000000",
        Email = "member@example.test", NextOfKin = "Contact", NextOfKinContact = "07000000001",
        Relationship = "Family", MembershipDate = new DateTime(2020, 1, 1)
    };

    //[Fact]
    //public async Task Expired_AccessToken_Should_Not_Clear_RefreshToken()
    //{
    //    // Arrange
    //    string expiredToken = GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock.SetupGet(x => x.AccessToken).Returns(expiredToken);

    //    CustomAuthStateProvider provider = new(_tokenStoreMock.Object, _mockLogger.Object);

    //    // Act
    //    await provider.GetAuthenticationStateAsync();

    //    // Assert
    //    _tokenStoreMock.Verify(x => x.Clear(), Times.Never);

    //    _tokenStoreMock.Verify(x => x.ClearAccessToken(), Times.Once);
    //}

    //[Fact]
    //public async Task Expired_Token_Should_Clear_Only_AccessToken()
    //{
    //    string expiredToken =
    //        GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock.SetupGet(x => x.AccessToken).Returns(expiredToken);

    //    CustomAuthStateProvider provider =new(_tokenStoreMock.Object, _mockLogger.Object);

    //    await provider.GetAuthenticationStateAsync();

    //    _tokenStoreMock.Verify(x => x.ClearAccessToken(), Times.Once);

    //    _tokenStoreMock.Verify(x => x.Clear(), Times.Never);
    //}

    //[Fact]
    //public async Task Expired_AccessToken_Should_Clear_Only_AccessToken()
    //{
    //    string expiredToken =
    //        GenerateExpiredJwt(Guid.NewGuid());

    //    _tokenStoreMock
    //        .SetupGet(x => x.AccessToken)
    //        .Returns(expiredToken);

    //    CustomAuthStateProvider provider =
    //        new(_tokenStoreMock.Object, _mockLogger.Object);

    //    await provider.GetAuthenticationStateAsync();

    //    _tokenStoreMock.Verify(
    //        x => x.ClearAccessToken(),
    //        Times.Once);

    //    _tokenStoreMock.Verify(
    //        x => x.Clear(),
    //        Times.Never);
    //}

    public class TestSuccessHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private string GenerateExpiredJwt(Guid memberId)
    {
        JwtSecurityTokenHandler tokenHandler = new();

        byte[] key = Encoding.ASCII.GetBytes(secretKey);

        SecurityTokenDescriptor descriptor = new()
        {
            Subject = new ClaimsIdentity(new[]
            {
            new Claim("sub", memberId.ToString())
        }),
            NotBefore = DateTime.UtcNow.AddHours(-2),
            Expires = DateTime.UtcNow.AddHours(-1),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key),
                SecurityAlgorithms.HmacSha256)
        };

        SecurityToken token = tokenHandler.CreateToken(descriptor);

        return tokenHandler.WriteToken(token);
    }
}
