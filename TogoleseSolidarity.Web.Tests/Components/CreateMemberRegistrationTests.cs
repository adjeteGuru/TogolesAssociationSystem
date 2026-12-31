using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class CreateMemberRegistrationTests : BunitContext
{
    private readonly Mock<IMemberService> members = new();
    private readonly Guid memberId = Guid.NewGuid();

    public CreateMemberRegistrationTests()
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", memberId.ToString()),
            new Claim("email", "member@example.test"),
            new Claim("given_name", "Member"),
            new Claim("family_name", "Example")
        }, "test");
        var authentication = new Mock<AuthenticationStateProvider>();
        authentication.Setup(p => p.GetAuthenticationStateAsync())
            .ReturnsAsync(new AuthenticationState(new ClaimsPrincipal(identity)));
        Services.AddSingleton(authentication.Object);
        Services.AddSingleton(members.Object);
        Services.AddSingleton(Mock.Of<IAlertService>());
    }

    [Fact]
    public void IncompleteRegistration_DisplaysSavedJoinDate_AndCanSubmit()
    {
        var joined = new DateTime(2026, 12, 5);
        members.Setup(m => m.IsMemberRegistrationComplete(memberId))
            .ReturnsAsync((false, new MemberRead { Id = memberId, MembershipDate = joined }));
        members.Setup(m => m.CreateMemberAsync(It.IsAny<MemberToAdd>()))
            .ReturnsAsync(new MemberRead { Id = memberId });

        var page = Render<CreateMember>();
        var date = page.Find("#MembershipDate");
        Assert.Equal("2026-12-05", date.GetAttribute("value"));
        Assert.True(date.HasAttribute("disabled"));

        page.Find("#Title").Change("Ms");
        page.Find("#Address").Change("1 Main Street");
        page.Find("#Postcode").Change("AB1 2CD");
        page.Find("#City").Change("London");
        var member = page.Instance.Member!;
        member.Telephone = "07123456789";
        member.NextOfKin = "Alex";
        member.Relationship = "Family";
        member.NextOfKinContact = "07123456780";
        page.Find("form").Submit();

        members.Verify(m => m.CreateMemberAsync(It.Is<MemberToAdd>(x => x.MembershipDate == joined)), Times.Once);
    }

    [Fact]
    public async Task NextOfKinSearch_ShowsProgressThenConfirmsSelection()
    {
        members.Setup(m => m.IsMemberRegistrationComplete(memberId))
            .ReturnsAsync((false, new MemberRead { Id = memberId, MembershipDate = new DateTime(2026, 12, 5) }));
        var lookup = new TaskCompletionSource<NextOfKinContact[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        members.Setup(m => m.FindNextOfKinAsync("Alex", It.IsAny<CancellationToken>())).Returns(lookup.Task);

        var page = Render<CreateMember>();
        page.Find("#kin-search").Change("Alex");
        var searching = page.FindAll("button").Single(button => button.TextContent.Trim() == "Search")
            .ClickAsync(new MouseEventArgs());
        page.WaitForAssertion(() =>
        {
            var searchButton = page.FindAll("button").Single(button => button.TextContent.Trim() == "Searching...");
            Assert.True(searchButton.HasAttribute("disabled"));
        });

        lookup.SetResult([new NextOfKinContact(Guid.NewGuid(), "Alex Member", "07123456780")]);
        await searching;
        page.FindAll("button").Single(button => button.TextContent.Contains("Use Alex Member")).Click();
        Assert.Contains("Contact selected: Alex Member", page.Find("[role=status]:has(.alert-success)").TextContent);
    }

    [Fact]
    public void IncompleteRegistration_MissingDate_ShowsRemediationAndDisablesSave()
    {
        members.Setup(m => m.IsMemberRegistrationComplete(memberId))
            .ReturnsAsync((false, new MemberRead { Id = memberId, MembershipDate = null }));

        var page = Render<CreateMember>();
        Assert.Contains("no recorded join date", page.Markup);
        Assert.True(page.Find("#member-update").HasAttribute("disabled"));
    }

    [Fact]
    public void IncompleteRegistration_MissingProfile_DisablesSave()
    {
        members.Setup(m => m.IsMemberRegistrationComplete(memberId))
            .ReturnsAsync((false, (MemberRead?)null));

        var page = Render<CreateMember>();
        Assert.Contains("profile could not be loaded", page.Markup);
        Assert.True(page.Find("#member-update").HasAttribute("disabled"));
    }

    [Fact]
    public void IncompleteRegistration_RetryLoadsProfileAndEnablesSave()
    {
        members.SetupSequence(m => m.IsMemberRegistrationComplete(memberId))
            .ReturnsAsync((false, (MemberRead?)null))
            .ReturnsAsync((false, new MemberRead { Id = memberId, MembershipDate = new DateTime(2026, 12, 5) }));

        var page = Render<CreateMember>();
        page.FindAll("button").Single(button => button.TextContent.Contains("Try again")).Click();

        page.WaitForAssertion(() => Assert.False(page.Find("#member-update").HasAttribute("disabled")));
        Assert.Equal("2026-12-05", page.Find("#MembershipDate").GetAttribute("value"));
    }
}
