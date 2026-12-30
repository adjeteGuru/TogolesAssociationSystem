using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class CreateClaimTests : BunitContext
{
    private readonly Mock<IClaimService> claims = new();

    public CreateClaimTests()
    {
        Services.AddSingleton(claims.Object);
        Services.AddSingleton(Mock.Of<IMemberService>());
        Services.AddSingleton(Mock.Of<IAlertService>());
    }

    [Fact]
    public void DeathClaim_IsDirectedToCampaignCreation()
    {
        var page = Render<CreateClaim>();

        Assert.Single(page.FindAll("select option"));
        Assert.Equal("Disability", page.Find("select option").TextContent);
        Assert.Equal("/campaincreate", page.Find("a").GetAttribute("href"));
    }

    [Fact]
    public void FailedClaimSubmission_CanBeRetried()
    {
        claims.Setup(c => c.CreateClaimAsync(It.IsAny<ClaimToAdd>()))
            .ReturnsAsync((ClaimReadDto)null!);
        var page = Render<CreateClaim>();
        page.Find("#name").Change("Support");
        page.Find("#desc").Change("Support claim");
        page.Find("#MemberFirstName").Change("Bob");
        page.Find("#MemberLastName").Change("Member");
        page.Find("#NextOfKinName").Change("Family");
        page.Find("#NextOfKinContact").Change("Contact");

        page.Find("form").Submit();

        page.WaitForAssertion(() => claims.Verify(c => c.CreateClaimAsync(It.IsAny<ClaimToAdd>()), Times.Once));
        Assert.False(page.Find("button[type=submit]").HasAttribute("disabled"));
        Assert.DoesNotContain("added successfully", page.Markup);
    }
}
