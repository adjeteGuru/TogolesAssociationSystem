using System.Security.Claims;
using System.Reflection;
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

public class UnpaidCampaignHistoryPaginationTests : BunitContext
{
    private readonly Mock<ICampaignService> _campaigns = new();
    private readonly List<(string? Search, bool Bypass, int Page, int Size)> _requests = new();
    private int _total = 45;

    public UnpaidCampaignHistoryPaginationTests()
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(x => x.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", Guid.NewGuid().ToString()) }, "test"))));
        Services.AddSingleton(auth.Object);
        Services.AddSingleton(_campaigns.Object);
        Services.AddSingleton(Mock.Of<IMemberService>());
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .ReturnsAsync((string? search, bool bypass, int page, int size) =>
            {
                _requests.Add((search, bypass, page, size));
                if (_total == 0) return Array.Empty<UnpaidMembersGroupedByCampaignResponse>();
                return new[] { new UnpaidMembersGroupedByCampaignResponse
                {
                    CampaignName = $"Campaign page {page}", Members = Array.Empty<MemberRead>(),
                    CurrentPage = page, PageSize = size, TotalCampaigns = _total,
                    TotalPages = (int)Math.Ceiling((double)_total / size)
                } };
            });
    }

    private static AngleSharp.Dom.IElement Previous(IRenderedComponent<UnpaidCampaignHistory> page) => page.Find("nav[aria-label='Campaign pagination'] li:first-child button");
    private static AngleSharp.Dom.IElement Next(IRenderedComponent<UnpaidCampaignHistory> page) => page.Find("nav[aria-label='Campaign pagination'] li:last-child button");
    private static AngleSharp.Dom.IElement Number(IRenderedComponent<UnpaidCampaignHistory> page, int number) =>
        page.FindAll("nav[aria-label='Campaign pagination'] button").Single(x => x.TextContent.Trim() == number.ToString());

    private static TaskCompletionSource<IEnumerable<UnpaidMembersGroupedByCampaignResponse>> PendingResponse() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static IEnumerable<UnpaidMembersGroupedByCampaignResponse> Response(string name, int page, int total = 45) =>
        new[] { new UnpaidMembersGroupedByCampaignResponse
        {
            CampaignName = name, Members = Array.Empty<MemberRead>(), CurrentPage = page,
            PageSize = 20, TotalCampaigns = total, TotalPages = (int)Math.Ceiling(total / 20d)
        } };

    private static T State<T>(IRenderedComponent<UnpaidCampaignHistory> page, string field) =>
        (T)typeof(UnpaidCampaignHistoryComponent).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page.Instance)!;

    private static Task InvokeHandler(IRenderedComponent<UnpaidCampaignHistory> page, string method, params object[] args) =>
        page.InvokeAsync(() => (Task)typeof(UnpaidCampaignHistoryComponent)
            .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(page.Instance, args)!);

    [Fact]
    public void Navigation_UsesRequestedPages_AndDisablesBoundaries()
    {
        var page = Render<UnpaidCampaignHistory>();
        page.WaitForAssertion(() => Assert.Contains("Campaign page 1", page.Markup));
        Assert.True(Previous(page).HasAttribute("disabled"));
        Assert.True(Number(page, 1).HasAttribute("disabled"));
        int calls = _requests.Count;
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        Assert.Equal(calls + 1, _requests.Count);
        Assert.Contains("Campaign page 2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);

        Number(page, 3).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 3, 20), _requests.Last()));
        Assert.Contains("Campaign page 3", page.Markup);
        Assert.Contains("41 - 45", page.Find(".pagination-info").TextContent);
        Assert.True(Next(page).HasAttribute("disabled"));
        Assert.True(Number(page, 3).HasAttribute("disabled"));
        Previous(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        Number(page, 1).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 1, 20), _requests.Last()));
        Assert.True(Previous(page).HasAttribute("disabled"));
    }

    [Fact]
    public void ChangingPageSize_ResetsToFirstPage_AndSameOrInvalidSizeDoesNotReload()
    {
        var page = Render<UnpaidCampaignHistory>();
        page.WaitForAssertion(() => Assert.Contains("Campaign page 1", page.Markup));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        page.Find(".pagination-container select").Change("10");
        page.WaitForAssertion(() => Assert.Equal(("", false, 1, 10), _requests.Last()));
        Assert.Contains("1 - 10", page.Find(".pagination-info").TextContent);
        Assert.True(Previous(page).HasAttribute("disabled"));
        int calls = _requests.Count;
        page.Find(".pagination-container select").Change("10");
        page.Find(".pagination-container select").Change("0");
        page.Find(".pagination-container select").Change("invalid");
        Assert.Equal(calls, _requests.Count);
    }

    [Fact]
    public void SinglePage_StillAllowsReducingPageSize()
    {
        _total = 15;
        var page = Render<UnpaidCampaignHistory>();
        page.WaitForAssertion(() => Assert.Contains("Campaign page 1", page.Markup));
        page.Find(".pagination-container select").Change("10");
        page.WaitForAssertion(() => Assert.Equal(("", false, 1, 10), _requests.Last()));
        Assert.False(Next(page).HasAttribute("disabled"));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 10), _requests.Last()));
        Assert.True(Next(page).HasAttribute("disabled"));
    }

    [Fact]
    public void Search_ResetsPage_AndIsRetainedWhenNavigating()
    {
        var page = Render<UnpaidCampaignHistory>();
        page.WaitForAssertion(() => Assert.Contains("Campaign page 1", page.Markup));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        page.Find("#search-lastname").Change("Smith");
        page.WaitForAssertion(() => Assert.Equal(("Smith", false, 1, 20), _requests.Last()));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal(("Smith", false, 2, 20), _requests.Last()));
        page.FindAll("button").Single(x => x.TextContent.Trim() == "Clear").Click();
        page.WaitForAssertion(() => Assert.Equal(("", false, 1, 20), _requests.Last()));
    }

    [Fact]
    public void EmptyHistory_DoesNotShowPagination()
    {
        _total = 0;
        var page = Render<UnpaidCampaignHistory>();
        page.WaitForAssertion(() => Assert.Contains("All Payments Complete!", page.Markup));
        Assert.Empty(page.FindAll(".pagination-container"));
        Assert.Equal(("", false, 1, 20), Assert.Single(_requests));
    }

    [Fact]
    public async Task OverlappingSearches_OlderCompletionDoesNotEndNewerLoading()
    {
        var first = PendingResponse();
        var second = PendingResponse();
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                return search switch
                {
                    "First" => first.Task,
                    "Second" => second.Task,
                    _ => Task.FromResult(Response("Initial", number))
                };
            });
        var page = Render<UnpaidCampaignHistory>();
        var firstChange = page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "First" });
        page.WaitForAssertion(() => Assert.Contains("Loading unpaid campaign history", page.Markup));
        var secondChange = page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Second" });
        page.WaitForAssertion(() => Assert.Equal(("Second", false, 1, 20), _requests.Last()));

        first.SetResult(Response("Old search", 1, 80));
        await firstChange;
        page.WaitForAssertion(() => Assert.Contains("Loading unpaid campaign history", page.Markup));
        Assert.True(State<bool>(page, "isLoading"));
        Assert.DoesNotContain("Old search", page.Markup);

        second.SetResult(Response("Latest search", 1, 25));
        await secondChange;
        page.WaitForAssertion(() => Assert.Contains("Latest search", page.Markup));
        Assert.Equal(25, State<int>(page, "totalCampaigns"));
        Assert.False(State<bool>(page, "isLoading"));
    }

    [Fact]
    public async Task DelayedPageNavigation_CannotOverlap_OrOverwriteNewerSearch()
    {
        var delayedPage = PendingResponse();
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                return search == "" && number == 2 ? delayedPage.Task :
                    Task.FromResult(Response(search == "Smith" ? "Search result" : "Initial", number, search == "Smith" ? 25 : 45));
            });
        var page = Render<UnpaidCampaignHistory>();
        var navigation = Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        int calls = _requests.Count;
        await InvokeHandler(page, "NextPage");
        await InvokeHandler(page, "PreviousPage");
        await InvokeHandler(page, "GoToPage", 3);
        await InvokeHandler(page, "HandlePageSizeChange", new ChangeEventArgs { Value = "10" });
        Assert.Equal(calls, _requests.Count);
        Assert.Equal(2, State<int>(page, "currentPage"));

        await page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Smith" });
        page.WaitForAssertion(() => Assert.Contains("Search result", page.Markup));
        delayedPage.SetResult(Response("Stale page", 2));
        await navigation;
        page.WaitForAssertion(() => Assert.Contains("Search result", page.Markup));
        Assert.DoesNotContain("Stale page", page.Markup);
        Assert.Equal(1, State<int>(page, "currentPage"));
        Assert.Equal(25, State<int>(page, "totalCampaigns"));
        Assert.Equal(2, State<int>(page, "totalPages"));
        Assert.Equal(20, State<int>(page, "pageSize"));
    }

    [Fact]
    public async Task EmptyLaterPage_RetriesFirstPageAndDisplaysRemainingCampaigns()
    {
        var shrunk = false;
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                if (shrunk && number == 2)
                    return Task.FromResult(Enumerable.Empty<UnpaidMembersGroupedByCampaignResponse>());
                var total = shrunk ? 7 : 25;
                return Task.FromResult<IEnumerable<UnpaidMembersGroupedByCampaignResponse>>(new[]
                {
                    new UnpaidMembersGroupedByCampaignResponse
                    {
                        CampaignName = shrunk ? "Remaining campaign" : "Initial campaign",
                        Members = Array.Empty<MemberRead>(), CurrentPage = number, PageSize = size,
                        TotalCampaigns = total, TotalPages = (int)Math.Ceiling((double)total / size)
                    }
                });
            });
        var page = Render<UnpaidCampaignHistory>();
        await page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Smith" });
        page.Find(".pagination-container select").Change("10");
        shrunk = true;
        var calls = _requests.Count;

        await Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        page.WaitForAssertion(() => Assert.Contains("Remaining campaign", page.Markup));
        Assert.Equal(new (string?, bool, int, int)[] { ("Smith", false, 2, 10), ("Smith", false, 1, 10) }, _requests.Skip(calls));
        Assert.DoesNotContain("No Results Found", page.Markup);
        Assert.Equal(1, State<int>(page, "currentPage"));
        Assert.Equal(1, State<int>(page, "totalPages"));
        Assert.Equal(7, State<int>(page, "totalCampaigns"));
        Assert.Contains("1 - 7", page.Find(".pagination-info").TextContent);
    }

    [Fact]
    public async Task EmptyPageAfterPopulatedResults_RetriesOnceThenResetsAllPaginationMetadata()
    {
        var delayedPage = PendingResponse();
        var initial = true;
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                if (number == 2) return delayedPage.Task;
                if (!initial) return Task.FromResult(Enumerable.Empty<UnpaidMembersGroupedByCampaignResponse>());
                initial = false;
                return Task.FromResult(Response("Initial", number));
            });
        var page = Render<UnpaidCampaignHistory>();
        var navigation = Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(2, State<int>(page, "currentPage")));
        delayedPage.SetResult(Array.Empty<UnpaidMembersGroupedByCampaignResponse>());
        await navigation;
        page.WaitForAssertion(() => Assert.Contains("All Payments Complete!", page.Markup));
        Assert.Equal(new (string?, bool, int, int)[] { ("", false, 1, 20), ("", false, 2, 20), ("", false, 1, 20) }, _requests);
        Assert.Empty(page.FindAll(".pagination-container"));
        Assert.Equal(1, State<int>(page, "currentPage"));
        Assert.Equal(1, State<int>(page, "totalPages"));
        Assert.Equal(0, State<int>(page, "totalCampaigns"));
        Assert.Empty(page.Instance.GroupedUnpaidMembers);
    }

    [Fact]
    public async Task EmptyLaterPageDuringBypassReload_PreservesBypassOnRetry()
    {
        var page = Render<UnpaidCampaignHistory>();
        await Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        _total = 0;
        var calls = _requests.Count;

        await InvokeHandler(page, "LoadGroupedUnpaidMembersAsync", true);

        Assert.Equal(new (string?, bool, int, int)[] { ("", true, 2, 20), ("", true, 1, 20) }, _requests.Skip(calls));
        Assert.Empty(page.Instance.GroupedUnpaidMembers);
        Assert.Equal(1, State<int>(page, "currentPage"));
    }

    [Fact]
    public async Task StaleEmptyLaterPage_DoesNotStartRetry()
    {
        var delayedPage = PendingResponse();
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                return search == "" && number == 2 ? delayedPage.Task :
                    Task.FromResult(Response(search == "Smith" ? "Latest search" : "Initial", number));
            });
        var page = Render<UnpaidCampaignHistory>();
        var navigation = Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(("", false, 2, 20), _requests.Last()));
        await page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Smith" });
        delayedPage.SetResult(Array.Empty<UnpaidMembersGroupedByCampaignResponse>());
        await navigation;

        Assert.Equal(new (string?, bool, int, int)[] { ("", false, 1, 20), ("", false, 2, 20), ("Smith", false, 1, 20) }, _requests);
        Assert.Contains("Latest search", page.Markup);
        Assert.Equal(1, State<int>(page, "currentPage"));
    }

    [Fact]
    public async Task StaleFirstPageRetry_DoesNotOverwriteNewerSearchOrEndItsLoading()
    {
        var retry = PendingResponse();
        var search = PendingResponse();
        var initial = true;
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? filter, bool bypass, int number, int size) =>
            {
                _requests.Add((filter, bypass, number, size));
                if (filter == "Smith") return search.Task;
                if (number == 2) return Task.FromResult(Enumerable.Empty<UnpaidMembersGroupedByCampaignResponse>());
                if (!initial) return retry.Task;
                initial = false;
                return Task.FromResult(Response("Initial", number));
            });
        var page = Render<UnpaidCampaignHistory>();
        var navigation = Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(3, _requests.Count));
        var searchChange = page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Smith" });
        page.WaitForAssertion(() => Assert.Equal(("Smith", false, 1, 20), _requests.Last()));

        retry.SetResult(Response("Stale retry", 1, 7));
        await navigation;
        Assert.True(State<bool>(page, "isLoading"));
        Assert.DoesNotContain("Stale retry", page.Markup);
        search.SetResult(Response("Latest search", 1, 25));
        await searchChange;
        page.WaitForAssertion(() => Assert.Contains("Latest search", page.Markup));
        Assert.Equal(25, State<int>(page, "totalCampaigns"));
        Assert.Equal(2, State<int>(page, "totalPages"));
        Assert.Equal(1, State<int>(page, "currentPage"));
        Assert.False(State<bool>(page, "isLoading"));
    }

    [Fact]
    public async Task EmptySearchAfterNavigation_ResetsMetadata_AndClearReloadsFirstPage()
    {
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                return Task.FromResult(search == "Nobody" ?
                    Enumerable.Empty<UnpaidMembersGroupedByCampaignResponse>() : Response("Campaign", number));
            });
        var page = Render<UnpaidCampaignHistory>();
        await Next(page).ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        await page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Nobody" });
        page.WaitForAssertion(() => Assert.Contains("No Results Found", page.Markup));
        Assert.Equal(("Nobody", false, 1, 20), _requests.Last());
        Assert.Equal(1, State<int>(page, "currentPage"));
        Assert.Equal(1, State<int>(page, "totalPages"));
        Assert.Equal(0, State<int>(page, "totalCampaigns"));
        Assert.Empty(page.FindAll(".pagination-container"));

        await page.FindAll("button").Single(x => x.TextContent.Trim() == "Clear Search")
            .ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Contains("Campaign", page.Markup));
        Assert.Equal(("", false, 1, 20), _requests.Last());
        Assert.Equal(45, State<int>(page, "totalCampaigns"));
    }

    [Fact]
    public async Task ClearSearch_SupersedesAnInFlightSearch()
    {
        var delayedSearch = PendingResponse();
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync(It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string? search, bool bypass, int number, int size) =>
            {
                _requests.Add((search, bypass, number, size));
                return search == "Smith" ? delayedSearch.Task : Task.FromResult(Response("Unfiltered", number));
            });
        var page = Render<UnpaidCampaignHistory>();
        var search = page.Find("#search-lastname").ChangeAsync(new ChangeEventArgs { Value = "Smith" });
        page.WaitForAssertion(() => Assert.Equal(("Smith", false, 1, 20), _requests.Last()));
        await page.FindAll("button").Single(x => x.TextContent.Trim() == "Clear")
            .ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());
        page.WaitForAssertion(() => Assert.Equal(("", false, 1, 20), _requests.Last()));
        delayedSearch.SetResult(Response("Stale search", 1, 80));
        await search;
        page.WaitForAssertion(() => Assert.Contains("Unfiltered", page.Markup));
        Assert.DoesNotContain("Stale search", page.Markup);
        Assert.Equal(45, State<int>(page, "totalCampaigns"));
    }

    [Fact]
    public async Task SearchFailure_IsPropagatedAndDoesNotBecomeAnEmptySuccess()
    {
        _campaigns.Setup(x => x.GetUnpaidMembersGroupedByCampaignAsync("Fail", false, 1, 20))
            .ThrowsAsync(new InvalidOperationException("Service failed"));
        var page = Render<UnpaidCampaignHistory>();
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            InvokeHandler(page, "OnSearchChanged", new ChangeEventArgs { Value = "Fail" }));
        Assert.Equal("Service failed", exception.Message);
        Assert.Single(page.Instance.GroupedUnpaidMembers);
        Assert.False(State<bool>(page, "isLoading"));
    }
}