using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class CreateCampainTests : BunitContext
{
    [Fact]
    public void FailedCreation_ShowsErrorInsteadOfSuccess()
    {
        var alerts = new AlertService();
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(a => a.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("isAdmin", "true")], "test"))));
        var members = new Mock<IMemberService>();
        members.Setup(m => m.GetAllExistingMembersAsync()).ReturnsAsync(
            [new MemberRead { FirstName = "Bob", LastName = "Member" }]);
        var campaigns = new Mock<ICampaignService>();
        campaigns.Setup(c => c.CreateAsync(It.IsAny<CampaignToAddDto>())).Returns(() =>
        {
            alerts.ShowAlert("Campaign creation could not be confirmed.");
            return Task.FromResult<CampaignReadDto>(null!);
        });
        Services.AddSingleton<AuthenticationStateProvider>(auth.Object);
        Services.AddSingleton<IMemberService>(members.Object);
        Services.AddSingleton<ICampaignService>(campaigns.Object);
        Services.AddSingleton<IAlertService>(alerts);

        var page = Render<CreateCampain>();
        page.WaitForElement("#memberFullName");
        page.Find("#name").Change("Memorial");
        page.Find("#desc").Change("Community support");
        page.Find("#amount").Change("10");
        page.Find("#memberFullName").Change("Bob Member");
        page.Find("form").Submit();

        page.WaitForAssertion(() => Assert.Contains("Campaign creation could not be confirmed.", page.Markup));
        Assert.Contains("Campaign creation not confirmed", page.Markup);
        Assert.DoesNotContain("Campaign Created Successfully!", page.Markup);
        Assert.False(page.Find("button[type=submit]").HasAttribute("disabled"));
    }
}
