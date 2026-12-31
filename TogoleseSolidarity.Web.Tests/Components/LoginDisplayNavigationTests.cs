using System.Security.Claims;
using Bunit;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Core.Validations;
using TogoleseSolidarity.Web.Layout;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class LoginDisplayNavigationTests : BunitContext
{
    private static readonly Guid MemberId = Guid.Parse("47db7001-64af-4f3d-af8b-90cd282cb002");

    public LoginDisplayNavigationTests()
    {
        var auth = AddAuthorization();
        auth.SetAuthorized("Member");
        auth.SetClaims(new Claim("sub", MemberId.ToString()));
        Services.AddSingleton(Mock.Of<IAuthService>());
        Services.AddSingleton(Mock.Of<IAlertService>());
        Services.AddSingleton<IValidator<ResetRequestModel>, ResetRequestModelValidator>();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Theory]
    [InlineData("/contributionreport")]
    [InlineData("/privacy")]
    public void CompleteProfile_DoesNotRedirectAwayFromRequestedPage(string path)
    {
        var members = new Mock<IMemberService>();
        members.Setup(service => service.IsMemberRegistrationComplete(MemberId))
            .ReturnsAsync((true, new MemberRead { Id = MemberId }));
        Services.AddSingleton(members.Object);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(path);

        var page = Render<LoginDisplay>();

        page.WaitForAssertion(() => members.Verify(service => service.IsMemberRegistrationComplete(MemberId), Times.Once));
        Assert.EndsWith(path, navigation.Uri);
    }

    [Fact]
    public void IncompleteProfile_StillRedirectsToProfileCompletion()
    {
        var members = new Mock<IMemberService>();
        members.Setup(service => service.IsMemberRegistrationComplete(MemberId))
            .ReturnsAsync((false, new MemberRead { Id = MemberId }));
        Services.AddSingleton(members.Object);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/contributionreport");

        var page = Render<LoginDisplay>();

        page.WaitForAssertion(() => Assert.EndsWith("/createmember", navigation.Uri));
    }

    [Fact]
    public void FailedProfileLookup_DoesNotRedirectToProfileCompletion()
    {
        var members = new Mock<IMemberService>();
        members.Setup(service => service.IsMemberRegistrationComplete(MemberId))
            .ReturnsAsync((false, (MemberRead?)null));
        Services.AddSingleton(members.Object);
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/memberdetail");

        var page = Render<LoginDisplay>();

        page.WaitForAssertion(() => members.Verify(service => service.IsMemberRegistrationComplete(MemberId), Times.Once));
        Assert.EndsWith("/memberdetail", navigation.Uri);
    }
}
