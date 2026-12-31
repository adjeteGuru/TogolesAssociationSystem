using System.Net;
using System.Reflection;
using System.Security.Claims;
using Bunit;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class MemberDetailPaginationTests : BunitContext
{
    private readonly Guid _id = Guid.NewGuid();
    private readonly Mock<IMemberService> _members = new();
    private readonly List<(int Page, int Size)> _requests = new();
    private int _total = 45;

    public MemberDetailPaginationTests()
    {
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(x => x.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim("sub", _id.ToString()) }, "test"))));
        Services.AddSingleton(auth.Object);
        Services.AddSingleton(_members.Object);
        Services.AddSingleton(Mock.Of<IAlertService>());
        Services.AddSingleton(Mock.Of<ICampaignService>());

        _members.Setup(x => x.GetMemberProfileAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, int page, int size, CancellationToken token) =>
            {
                _requests.Add((page, size));
                return (new MemberRead
                {
                    Id = _id, FirstName = "Test", LastName = "Member",
                    Title = "Mr", NextOfKin = "Contact", NextOfKinContact = "07000000000",
                    Relationship = "Family", MembershipDate = new DateTime(2020, 1, 1),
                    CurrentPage = page, PageSize = size, TotalContributionsCount = _total,
                    TotalPages = (int)Math.Ceiling((double)_total / size),
                    Memberships = _total == 0 ? [] : [new ContributionReadDto { CampaignName = $"Contribution page {page}" }]
                }, HttpStatusCode.OK);
            });
    }

    private IRenderedComponent<MemberDetail> RenderPage() => Render<MemberDetail>(p => p.Add(x => x.Id, _id));
    private static AngleSharp.Dom.IElement Previous(IRenderedComponent<MemberDetail> page) => page.Find("nav[aria-label='Contribution history pagination'] li:first-child button");
    private static AngleSharp.Dom.IElement Next(IRenderedComponent<MemberDetail> page) => page.Find("nav[aria-label='Contribution history pagination'] li:last-child button");
    private static AngleSharp.Dom.IElement Number(IRenderedComponent<MemberDetail> page, int number) =>
        page.FindAll("nav[aria-label='Contribution history pagination'] button").Single(x => x.TextContent.Trim() == number.ToString());

    [Fact]
    public void Navigation_UsesRequestedPages_AndDisablesBoundaries()
    {
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("Contribution page 1", page.Markup));
        Assert.True(Previous(page).HasAttribute("disabled"));
        Assert.True(Number(page, 1).HasAttribute("disabled"));
        Assert.Equal("Previous contribution page", Previous(page).GetAttribute("aria-label"));
        Assert.Equal("Next contribution page", Next(page).GetAttribute("aria-label"));
        Assert.Contains("Previous", Previous(page).TextContent);
        Assert.Contains("Next", Next(page).TextContent);
        Assert.Equal("contribution-page-size", page.Find("label[for='contribution-page-size']").GetAttribute("for"));
        Assert.Contains("pagination-page-size", page.Find("#contribution-page-size").ClassList);
        Assert.All(page.FindAll("nav[aria-label='Contribution history pagination'] button"), button => Assert.Equal("button", button.GetAttribute("type")));

        int calls = _requests.Count;
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal((2, 20), _requests.Last()));
        Assert.Equal(calls + 1, _requests.Count);
        Assert.Contains("Contribution page 2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);

        Number(page, 3).Click();
        page.WaitForAssertion(() => Assert.Equal((3, 20), _requests.Last()));
        Assert.Contains("Contribution page 3", page.Markup);
        Assert.Contains("41 - 45", page.Find(".pagination-info").TextContent);
        Assert.True(Next(page).HasAttribute("disabled"));
        Assert.True(Number(page, 3).HasAttribute("disabled"));

        Previous(page).Click();
        page.WaitForAssertion(() => Assert.Equal((2, 20), _requests.Last()));
        Number(page, 1).Click();
        page.WaitForAssertion(() => Assert.Equal((1, 20), _requests.Last()));
        Assert.True(Previous(page).HasAttribute("disabled"));
    }

    [Fact]
    public async Task PendingPageLoad_DisablesControls_AndIgnoresRapidPaginationEvents()
    {
        var pending = new TaskCompletionSource<(MemberRead?, HttpStatusCode)>(TaskCreationOptions.RunContinuationsAsynchronously);
        _members.Setup(x => x.GetMemberProfileAsync(_id, 2, 20, It.IsAny<CancellationToken>()))
            .Callback(() => _requests.Add((2, 20)))
            .Returns(pending.Task);

        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("Contribution page 1", page.Markup));
        var click = Next(page).ClickAsync(new());
        page.WaitForAssertion(() => Assert.Contains("Loading contributions...", page.Markup));
        Assert.False(click.IsCompleted);
        Assert.Equal((2, 20), _requests.Last());
        int calls = _requests.Count;
        Assert.All(page.FindAll("nav[aria-label='Contribution history pagination'] button"),
            button => Assert.True(button.HasAttribute("disabled")));
        Assert.True(page.Find(".pagination-container select").HasAttribute("disabled"));
        var getToken = typeof(MemberDetailComponent).GetMethod("GetTokenSafely", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var loadToken = (CancellationToken)getToken.Invoke(page.Instance, null)!;

        // Simulate events already queued before the controls were disabled.
        await Next(page).ClickAsync(new());
        foreach (var (method, arguments) in new (string, object[])[]
        {
            ("NextPage", []), ("PreviousPage", []), ("GoToPage", [3]), ("ChangePageSize", [10])
        })
        {
            var handler = typeof(MemberDetailComponent).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic)!;
            await page.InvokeAsync(() => (Task)handler.Invoke(page.Instance, arguments)!);
            Assert.False(loadToken.IsCancellationRequested);
            Assert.Equal(calls, _requests.Count);
            Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
            Assert.Equal("2", page.Find("nav[aria-label='Contribution history pagination'] li.active button").TextContent.Trim());
        }

        Assert.True(Number(page, 2).HasAttribute("disabled"));

        pending.SetResult((new MemberRead
        {
            Id = _id, FirstName = "Test", LastName = "Member", CurrentPage = 2, PageSize = 20,
            Title = "Mr", NextOfKin = "Contact", NextOfKinContact = "07000000000",
            Relationship = "Family", MembershipDate = new DateTime(2020, 1, 1),
            TotalContributionsCount = 45, TotalPages = 3,
            Memberships = [new ContributionReadDto { CampaignName = "Contribution page 2" }]
        }, HttpStatusCode.OK));
        await click;
        page.WaitForAssertion(() => Assert.Contains("Contribution page 2", page.Markup));
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
        Assert.False(Previous(page).HasAttribute("disabled"));
        Assert.False(Next(page).HasAttribute("disabled"));
        Assert.False(page.Find(".pagination-container select").HasAttribute("disabled"));

        Next(page).Click();
        page.WaitForAssertion(() => Assert.Contains("Contribution page 3", page.Markup));
        Assert.Equal((3, 20), _requests.Last());
    }

    [Fact]
    public void FailedPageLoad_KeepsDisplayedPageAndRetriesTheRequestedPage()
    {
        _members.SetupSequence(x => x.GetMemberProfileAsync(_id, 2, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync((null, HttpStatusCode.ServiceUnavailable))
            .ReturnsAsync((new MemberRead
            {
                Id = _id, Title = "Mr", NextOfKin = "Contact", NextOfKinContact = "07000000000",
                Relationship = "Family", MembershipDate = new DateTime(2020, 1, 1),
                CurrentPage = 2, PageSize = 20, TotalContributionsCount = 45, TotalPages = 3,
                Memberships = [new ContributionReadDto { CampaignName = "Contribution page 2" }]
            }, HttpStatusCode.OK));

        var page = RenderPage();
        Next(page).Click();

        Assert.Contains("The service is busy", page.Find("[role='alert']").TextContent);
        Assert.Contains("Contribution page 1", page.Markup);
        Assert.Contains("1 - 20", page.Find(".pagination-info").TextContent);
        page.Find("[role='alert'] button").Click();

        Assert.Empty(page.FindAll("[role='alert']"));
        Assert.Contains("Contribution page 2", page.Markup);
        Assert.Contains("21 - 40", page.Find(".pagination-info").TextContent);
        _members.Verify(x => x.GetMemberProfileAsync(_id, 2, 20, It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public void ChangingPageSize_ResetsToFirstPage_AndSameSizeDoesNotReload()
    {
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("Contribution page 1", page.Markup));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal((2, 20), _requests.Last()));
        page.Find(".pagination-container select").Change("10");
        page.WaitForAssertion(() => Assert.Equal((1, 10), _requests.Last()));
        Assert.Contains("1 - 10", page.Find(".pagination-info").TextContent);
        Assert.True(Previous(page).HasAttribute("disabled"));
        int calls = _requests.Count;
        page.Find(".pagination-container select").Change("10");
        Assert.Equal(calls, _requests.Count);
    }

    [Fact]
    public void SinglePage_StillAllowsReducingPageSize()
    {
        _total = 15;
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("Contribution page 1", page.Markup));
        page.Find(".pagination-container select").Change("10");
        page.WaitForAssertion(() => Assert.Equal((1, 10), _requests.Last()));
        Assert.False(Next(page).HasAttribute("disabled"));
        Next(page).Click();
        page.WaitForAssertion(() => Assert.Equal((2, 10), _requests.Last()));
        Assert.True(Next(page).HasAttribute("disabled"));
    }

    [Fact]
    public void EmptyHistory_DoesNotShowPagination()
    {
        _total = 0;
        var page = RenderPage();
        page.WaitForAssertion(() => Assert.Contains("No Contributions Yet", page.Markup));
        Assert.Empty(page.FindAll(".pagination-container"));
        Assert.All(_requests, request => Assert.Equal((1, 20), request));
    }
}