using Bunit;
using Bunit.TestDoubles;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Core.Validations;
using TogoleseSolidarity.Web.Layout;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class AdministratorNavigationTests : BunitContext
{
    public AdministratorNavigationTests()
    {
        Services.AddSingleton(TestCommunitySettings.Togo());
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(Mock.Of<IAuthService>());
        Services.AddSingleton(Mock.Of<IMemberService>());
        Services.AddSingleton(Mock.Of<IAlertService>());
        Services.AddSingleton<IValidator<ResetRequestModel>, ResetRequestModelValidator>();
    }

    [Fact]
    public void Admin_SeesAdministratorsLink()
    {
        var auth = AddAuthorization();
        auth.SetAuthorized("Admin");
        auth.SetPolicies("AdminPrivilege");

        var menu = Render<NavMenu>();
        Assert.Single(menu.FindAll("a[href='/administrators']"));
        Assert.Equal("/memberlist", menu.Find("a.navbar-brand").GetAttribute("href"));
        Assert.Equal("/memberlist", menu.FindAll("a").Single(link => link.TextContent.Trim() == "Home").GetAttribute("href"));
    }

    [Fact]
    public void NonAdmin_DoesNotSeeAdministratorsLink()
    {
        var auth = AddAuthorization();
        auth.SetAuthorized("Member");

        var menu = Render<NavMenu>();
        Assert.Empty(menu.FindAll("a[href='/administrators']"));
        Assert.Equal("/memberdetail", menu.Find("a.navbar-brand").GetAttribute("href"));
        Assert.Equal("/memberdetail", menu.FindAll("a").Single(link => link.TextContent.Trim() == "Home").GetAttribute("href"));
    }

    [Fact]
    public void AdministratorPage_RequiresAdminPolicy()
    {
        var authorization = typeof(AdministratorManagement).GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>().Single();
        var route = typeof(AdministratorManagement).GetCustomAttributes(typeof(RouteAttribute), true)
            .Cast<RouteAttribute>().Single();
        Assert.Equal("AdminPrivilege", authorization.Policy);
        Assert.Equal("/administrators", route.Template);
    }
}
