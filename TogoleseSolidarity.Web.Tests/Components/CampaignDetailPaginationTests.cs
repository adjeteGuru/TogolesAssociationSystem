using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class CampaignDetailPaginationTests : BunitContext
{
    private readonly Guid _id = Guid.NewGuid();
    private readonly Mock<IMemberService> _members = new();
    private readonly Mock<ICampaignService> _campaigns = new();
    private readonly List<(Guid Id, int Paid, int Unpaid, bool Bypass)> _requests = [];
    private int _paidTotal = 41;
    private int _unpaidTotal = 21;

    public CampaignDetailPaginationTests()
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(x => x.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", _id.ToString())], "test"))));
        Services.AddSingleton(auth.Object);
        Services.AddSingleton(_members.Object);
        Services.AddSingleton(_campaigns.Object);
        _campaigns.Setup(x => x.GetCampaignByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => new CampaignReadDto { CampaignName = $"Campaign {id}" });
        _members.Setup(x => x.GetCampaignMembersAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<bool>()))
            .ReturnsAsync((Guid id, int paid, int paidSize, int unpaid, int unpaidSize, bool bypass) =>
            {
                _requests.Add((id, paid, unpaid, bypass));
                return Response(paid, unpaid, _paidTotal, _unpaidTotal);
            });
    }

    private static CampaignMembersResponse Response(int paid, int unpaid, int paidTotal, int unpaidTotal) => new()
    {
        PaidMembers = paidTotal == 0 ? [] : [new MemberRead { FirstName = "Paid", LastName = $"PaidPage{paid}" }],
        UnpaidMembers = unpaidTotal == 0 ? [] : [new MemberRead { FirstName = "Unpaid", LastName = $"UnpaidPage{unpaid}" }],
        PaidTotalCount = paidTotal,
        PaidTotalPages = (int)Math.Ceiling(paidTotal / 20d),
        UnpaidTotalCount = unpaidTotal,
        UnpaidTotalPages = (int)Math.Ceiling(unpaidTotal / 20d),
        TotalAmount = 100
    };

    private IRenderedComponent<CampaignDetail> RenderPage() => Render<CampaignDetail>(p => p.Add(x => x.Id, _id));
    private static AngleSharp.Dom.IElement Button(IRenderedComponent<CampaignDetail> page, string direction, string group) =>
        page.Find($"button[aria-label='{direction} {group} page']");
    private static string Nav(IRenderedComponent<CampaignDetail> page, string group) =>
        page.Find($"nav[aria-label='{group} members pagination']").TextContent;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DeathCampaign_ContactLinkIsShownOnlyToAdministrators(bool isAdmin)
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(x => x.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", _id.ToString()), new Claim("isAdmin", isAdmin.ToString())], "test"))));
        Services.AddSingleton(auth.Object);
        _campaigns.Setup(x => x.GetCampaignByIdAsync(_id))
            .ReturnsAsync(new CampaignReadDto { CampaignName = "Memorial", ClaimType = ClaimType.Death });

        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("Memorial", page.Markup));
        Assert.Equal(isAdmin, page.FindAll($"a[href='/death-campaign-contact/{_id}']").Count == 1);
    }

    [Fact]
    public void Navigation_UsesIndependentPagesAndMetadata_AtBothBoundaries()
    {
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
        Assert.Contains("Page 1 of 3", Nav(page, "Paid"));
        Assert.All(page.FindAll("nav[aria-label$='members pagination']"), nav => Assert.Contains("flex-wrap", nav.ClassList));
        Assert.Contains("41 total paid", Nav(page, "Paid"));
        Assert.Contains("21 total unpaid", Nav(page, "Unpaid"));
        Assert.Contains("66%", page.Find(".campaign-stats").TextContent);
        Assert.Contains("41", page.Find(".campaign-stats").TextContent);
        Assert.True(Button(page, "Previous", "paid").HasAttribute("disabled"));
        Assert.True(Button(page, "Previous", "unpaid").HasAttribute("disabled"));

        Button(page, "Next", "paid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 2, 1, false), _requests.Last()));
        Assert.Contains("PaidPage2", page.Markup);
        Assert.Contains("UnpaidPage1", page.Markup);
        Button(page, "Next", "unpaid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 2, 2, false), _requests.Last()));
        Assert.Contains("UnpaidPage2", page.Markup);
        Assert.True(Button(page, "Next", "unpaid").HasAttribute("disabled"));
        Button(page, "Next", "paid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 3, 2, false), _requests.Last()));
        Assert.True(Button(page, "Next", "paid").HasAttribute("disabled"));
        Button(page, "Previous", "unpaid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 3, 1, false), _requests.Last()));
        Assert.True(Button(page, "Previous", "unpaid").HasAttribute("disabled"));
        Button(page, "Previous", "paid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 2, 1, false), _requests.Last()));
        Button(page, "Previous", "paid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 1, 1, false), _requests.Last()));
        Assert.True(Button(page, "Previous", "paid").HasAttribute("disabled"));
        Assert.All(page.FindAll("nav[aria-label$='members pagination'] button"), b => Assert.Equal("button", b.GetAttribute("type")));
    }

    [Theory]
    [InlineData("paid")]
    [InlineData("unpaid")]
    public void EmptyFilteredPage_KeepsNavigationAvailable_AndSearchIsExplicitlyPageLocal(string group)
    {
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
        page.Find($"#search-{group}-lastname").Input("no match");
        Assert.Contains("only the current", page.Find($"#{group}-search-help").TextContent);
        Assert.Contains("No Results Found", page.Markup);
        Assert.False(Button(page, "Next", group).HasAttribute("disabled"));
        Button(page, "Next", group).Click();
        page.WaitForAssertion(() => Assert.Equal(group == "paid" ? (2, 1) : (1, 2), (_requests.Last().Paid, _requests.Last().Unpaid)));
        Assert.Contains("No Results Found", page.Markup);
        Assert.False(Button(page, "Previous", group).HasAttribute("disabled"));
        Button(page, "Previous", group).Click();
        page.WaitForAssertion(() => Assert.Equal((1, 1), (_requests.Last().Paid, _requests.Last().Unpaid)));
    }

    [Fact]
    public void EmptyLists_ShowZeroTotalsAndDisabledControls()
    {
        _paidTotal = _unpaidTotal = 0;
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("0 total paid", Nav(page, "Paid")));
        Assert.Contains("Page 1 of 1", Nav(page, "Unpaid"));
        Assert.Contains("0%", page.Find(".campaign-stats").TextContent);
        Assert.All(page.FindAll("nav[aria-label$='members pagination'] button"), button => Assert.True(button.HasAttribute("disabled")));
    }

    [Fact]
    public async Task Loading_DisablesBothGroups_AndIgnoresRapidClicks()
    {
        var pending = new TaskCompletionSource<CampaignMembersResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _members.Setup(x => x.GetCampaignMembersAsync(_id, 2, 20, 1, 20, false)).Returns(() => pending.Task);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
        var click = Button(page, "Next", "paid").ClickAsync(new());
        page.WaitForAssertion(() => Assert.True(Button(page, "Next", "unpaid").HasAttribute("disabled")));
        Assert.True(Button(page, "Previous", "paid").HasAttribute("disabled"));
        pending.SetResult(Response(2, 1, 41, 21));
        await click;
        page.WaitForAssertion(() => Assert.Contains("PaidPage2", page.Markup));
        Assert.False(Button(page, "Next", "unpaid").HasAttribute("disabled"));
    }

    [Fact]
    public async Task CampaignChange_DiscardsOldMemberResponse()
    {
        var pending = new TaskCompletionSource<CampaignMembersResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _members.Setup(x => x.GetCampaignMembersAsync(_id, 2, 20, 1, 20, false)).Returns(() => pending.Task);
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
        var oldClick = Button(page, "Next", "paid").ClickAsync(new());
        page.WaitForAssertion(() => Assert.True(Button(page, "Next", "unpaid").HasAttribute("disabled")));
        Guid newId = Guid.NewGuid();
        await page.InvokeAsync(() => page.Instance.SetParametersAsync(ParameterView.FromDictionary(
            new Dictionary<string, object?> { [nameof(CampaignDetail.Id)] = newId })));
        page.WaitForAssertion(() => Assert.Contains($"Campaign {newId}", page.Markup));
        pending.SetResult(Response(2, 1, 99, 99));
        await oldClick;
        page.WaitForAssertion(() => Assert.Contains("41 total paid", Nav(page, "Paid")));
        Assert.Contains("PaidPage1", page.Markup);
        Assert.DoesNotContain("PaidPage2", page.Markup);
        Assert.Contains("Page 1 of 3", Nav(page, "Paid"));
    }

    [Fact]
    public void ShrinkingResults_RefetchesOutOfRangePage()
    {
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
        Button(page, "Next", "unpaid").Click();
        page.WaitForAssertion(() => Assert.Contains("UnpaidPage2", page.Markup));
        _unpaidTotal = 1;
        Button(page, "Next", "paid").Click();
        page.WaitForAssertion(() => Assert.Equal((_id, 2, 1, false), _requests.Last()));
        Assert.Contains((_id, 2, 2, false), _requests);
        Assert.Contains("UnpaidPage1", page.Markup);
        Assert.Contains("Page 1 of 1", Nav(page, "Unpaid"));
    }
}
