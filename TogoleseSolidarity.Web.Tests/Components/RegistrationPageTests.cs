using Bunit;
using FluentValidation;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Validations;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class RegistrationPageTests : BunitContext
{
    public RegistrationPageTests()
    {
        Services.AddSingleton(TestCommunitySettings.Togo());
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(Mock.Of<IAuthService>());
        Services.AddSingleton<IValidator<MemberRegisterRequestModel>, MemberRegisterRequestValidator>();
    }

    [Fact]
    public void RegistrationPage_ShowsRegistrationForm()
    {
        var page = Render<Register>();

        Assert.NotEmpty(page.FindAll(".registration-modal-overlay"));
        Assert.Contains("Create Your Account", page.Markup);
        Assert.Contains("Create Account", page.Markup);
    }

    [Fact]
    public void RegistrationPage_CancelReturnsToAboutUs()
    {
        var page = Render<Register>();
        page.FindAll("button").Single(button => button.TextContent.Contains("Cancel")).Click();

        var navigation = Services.GetRequiredService<NavigationManager>();
        page.WaitForAssertion(() => Assert.EndsWith("/aboutus", navigation.Uri));
    }
}
