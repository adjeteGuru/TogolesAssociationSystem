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

public class PaginationFailureRecoveryTests : BunitContext
{
    private readonly Mock<IMemberService> members = new();
    private readonly Mock<ICampaignService> campaigns = new();
    private readonly Guid id = Guid.NewGuid();

    public PaginationFailureRecoveryTests()
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(a => a.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "member")], "test"))));
        Services.AddSingleton(auth.Object);
        Services.AddSingleton(members.Object);
        Services.AddSingleton(campaigns.Object);
        campaigns.Setup(c => c.GetCampaignByIdAsync(It.IsAny<Guid>())).ReturnsAsync(new CampaignReadDto { CampaignName = "Example" });
    }

    [Theory]
    [InlineData("paid")]
    [InlineData("unpaid")]
    public void Campaign_PageFailurePreservesBothListsAndPages_RetryLoadsRequestedPage(string group)
    {
        bool fail = true;
        members.Setup(m => m.GetCampaignMembersAsync(id, It.IsAny<int>(), 20, It.IsAny<int>(), 20, false))
            .Returns((Guid _, int paid, int ps, int unpaid, int us, bool bypass) =>
                fail && (paid == 2 || unpaid == 2)
                    ? Task.FromException<CampaignMembersResponse>(new HttpRequestException("private error"))
                    : Task.FromResult(Members(paid, unpaid)));
        var page = Render<CampaignDetail>(p => p.Add(x => x.Id, id));
        page.Find($"button[aria-label='Next {group} page']").Click();
        page.WaitForAssertion(() => Assert.Contains("Unable to load campaign details", page.Find("[role=alert]").TextContent));
        Assert.Contains("PaidPage1", page.Markup);
        Assert.Contains("UnpaidPage1", page.Markup);
        Assert.Contains("Page 1 of 3", page.Find("nav[aria-label='Paid members pagination']").TextContent);
        Assert.Contains("Page 1 of 3", page.Find("nav[aria-label='Unpaid members pagination']").TextContent);
        Assert.DoesNotContain("private error", page.Markup);
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains(group == "paid" ? "PaidPage2" : "UnpaidPage2", page.Markup));
        Assert.Empty(page.FindAll("[role=alert]"));
    }

    [Fact]
    public void Campaign_InitialFailureShowsRetryNotEmptySuccess()
    {
        bool fail = true;
        members.Setup(m => m.GetCampaignMembersAsync(id, 1, 20, 1, 20, false))
            .Returns(() => fail ? Task.FromException<CampaignMembersResponse>(new HttpRequestException()) : Task.FromResult(Members(1, 1)));
        var page = Render<CampaignDetail>(p => p.Add(x => x.Id, id));
        Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent);
        Assert.DoesNotContain("No Paid Contributions", page.Markup);
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains("PaidPage1", page.Markup));
    }

    [Fact]
    public void Campaign_FailedPaymentRefreshDoesNotMutateDisplayedMember()
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(a => a.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("isAdmin", "true")], "test"))));
        Services.AddSingleton(auth.Object);
        var membership = new ContributionReadDto { Id = Guid.NewGuid(), CampaignId = id, Amount = 10, PaymentStatus = PaymentStatus.Unpaid };
        var response = new CampaignMembersResponse
        {
            PaidMembers = [],
            UnpaidMembers = [new MemberRead { FirstName = "Unpaid", LastName = "Member", Memberships = [membership] }],
            PaidTotalPages = 1, UnpaidTotalPages = 1, UnpaidTotalCount = 1
        };
        members.Setup(m => m.GetCampaignMembersAsync(id, 1, 20, 1, 20, false)).ReturnsAsync(response);
        members.Setup(m => m.GetCampaignMembersAsync(id, 1, 20, 1, 20, true))
            .ThrowsAsync(new HttpRequestException("private error"));
        var page = Render<CampaignDetail>(p => p.Add(x => x.Id, id));
        page.Find("button[title='Mark as paid']").Click();
        page.FindAll("button").Single(b => b.TextContent.Contains("Confirm Payment")).Click();
        page.WaitForAssertion(() => Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent));
        Assert.Equal(PaymentStatus.Unpaid, membership.PaymentStatus);
        Assert.Equal(10, membership.Amount);
        Assert.Contains("Member", page.Markup);
    }

    [Fact]
    public void History_PageFailurePreservesDataAndPage_RetryLoadsRequestedPage()
    {
        bool fail = true;
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, It.IsAny<int>(), 20))
            .Returns((string? search, bool bypass, int number, int size) =>
                fail && number == 3 ? Task.FromException<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new HttpRequestException("private error"))
                    : Task.FromResult(History(number)));
        var page = Render<UnpaidCampaignHistory>();
        NextHistory(page).Click();
        page.WaitForAssertion(() => Assert.Contains("HistoryPage2", page.Markup));
        NextHistory(page).Click();
        page.WaitForAssertion(() => Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent));
        Assert.Contains("HistoryPage2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
        Assert.DoesNotContain("private error", page.Markup);
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains("HistoryPage3", page.Markup));
        Assert.Empty(page.FindAll("[role=alert]"));
    }

    [Fact]
    public void History_InitialFailureShowsRetryNotEmptySuccess()
    {
        bool fail = true;
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, 1, 20))
            .Returns(() => fail ? Task.FromException<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new HttpRequestException()) : Task.FromResult(History(1)));
        var page = Render<UnpaidCampaignHistory>();
        Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent);
        Assert.DoesNotContain("All Payments Complete", page.Markup);
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains("HistoryPage1", page.Markup));
    }

    [Fact]
    public void History_SearchFailureRestoresPriorPageAndSearch_RetryUsesFailedSearch()
    {
        bool fail = true;
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, It.IsAny<int>(), 20))
            .Returns((string? search, bool bypass, int number, int size) =>
                fail && search == "Smith" ? Task.FromException<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new HttpRequestException())
                    : Task.FromResult(History(number, search == "Smith" ? "SearchResult" : null)));
        var page = Render<UnpaidCampaignHistory>();
        NextHistory(page).Click();
        page.Find("#search-lastname").Change("Smith");
        page.WaitForAssertion(() => Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent));
        Assert.Contains("HistoryPage2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
        Assert.Equal("", page.Find("#search-lastname").GetAttribute("value"));
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains("SearchResult", page.Markup));
        Assert.Equal("Smith", page.Find("#search-lastname").GetAttribute("value"));
    }

    [Fact]
    public void History_FailedPageSizeChangeRestoresPreviousSizeAndPage()
    {
        bool fail = true;
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
                fail && size == 10 ? Task.FromException<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new HttpRequestException())
                    : Task.FromResult(History(number)));
        var page = Render<UnpaidCampaignHistory>();
        NextHistory(page).Click();
        page.Find(".pagination-container select").Change("10");
        Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
        Assert.Equal("20", page.Find(".pagination-container option[selected]").GetAttribute("value"));
        fail = false;
        page.Find("[role=alert] button").Click();
        page.WaitForAssertion(() => Assert.Contains("HistoryPage1", page.Markup));
        campaigns.Verify(c => c.GetUnpaidMembersGroupedByCampaignAsync("", false, 1, 10), Times.Exactly(2));
    }

    [Fact]
    public void History_FailedFallbackRefetchPreservesPriorPage()
    {
        bool failing = false;
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, It.IsAny<int>(), 20))
            .Returns((string? search, bool bypass, int number, int size) =>
                failing && number == 3 ? Task.FromResult(Enumerable.Empty<UnpaidMembersGroupedByCampaignResponse>()) :
                failing && number == 1 ? Task.FromException<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new HttpRequestException()) :
                Task.FromResult(History(number)));
        var page = Render<UnpaidCampaignHistory>();
        NextHistory(page).Click();
        failing = true;
        NextHistory(page).Click();
        page.WaitForAssertion(() => Assert.Contains("Unable to load", page.Find("[role=alert]").TextContent));
        Assert.Contains("HistoryPage2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
    }

    [Fact]
    public async Task History_StaleFailureDoesNotReplaceNewerSuccess()
    {
        var pending = new TaskCompletionSource<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(TaskCreationOptions.RunContinuationsAsynchronously);
        campaigns.Setup(c => c.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), false, It.IsAny<int>(), 20))
            .Returns((string? search, bool bypass, int number, int size) => search == "Old" ? pending.Task : Task.FromResult(History(number, search)));
        var page = Render<UnpaidCampaignHistory>();
        var old = page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Old" });
        await page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "New" });
        pending.SetException(new HttpRequestException("private error"));
        await old;
        page.WaitForAssertion(() => Assert.Contains("New", page.Markup));
        Assert.Empty(page.FindAll("[role=alert]"));
    }

    private static AngleSharp.Dom.IElement NextHistory(IRenderedComponent<UnpaidCampaignHistory> page) =>
        page.Find("nav[aria-label='Campaign pagination'] li:last-child button");

    private static CampaignMembersResponse Members(int paid, int unpaid) => new()
    {
        PaidMembers = [new MemberRead { FirstName = "Paid", LastName = $"PaidPage{paid}" }],
        UnpaidMembers = [new MemberRead { FirstName = "Unpaid", LastName = $"UnpaidPage{unpaid}" }],
        PaidTotalCount = 50, PaidTotalPages = 3, UnpaidTotalCount = 50, UnpaidTotalPages = 3
    };

    private static IEnumerable<UnpaidMembersGroupedByCampaignResponse> History(int page, string? name = null) =>
        [new UnpaidMembersGroupedByCampaignResponse { CampaignName = name ?? $"HistoryPage{page}", Members = [], CurrentPage = page, PageSize = 20, TotalCampaigns = 50, TotalPages = 3 }];
}