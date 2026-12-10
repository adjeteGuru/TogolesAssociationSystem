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

public class MemberListPaginationTests : BunitContext
{
    private readonly Mock<IMemberService> service = new();
    private readonly List<(int Page, int Size, string? Filter)> requests = [];
    private readonly List<MemberRead> members = Enumerable.Range(1, 45)
        .Select(i => new MemberRead { Id = Guid.NewGuid(), FirstName = $"Member{i:00}", LastName = i <= 25 ? "Kossi" : "Other" })
        .ToList();
    private int total;
    private TaskCompletionSource? pageTwoGate;

    public MemberListPaginationTests()
    {
        var id = Guid.NewGuid();
        var auth = new Mock<AuthenticationStateProvider>();
        auth.Setup(x => x.GetAuthenticationStateAsync()).ReturnsAsync(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim("isAdmin", "true"), new Claim("name", "Test Admin")], "test"))));
        Services.AddSingleton(auth.Object);
        Services.AddSingleton(service.Object);
        Services.AddSingleton(Mock.Of<IAlertService>());
        service.Setup(x => x.CheckExistingMemberByNameAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>())).ReturnsAsync(id);
        service.Setup(x => x.GetMemberByIdAsync(id, 1, 20)).ReturnsAsync(new MemberRead { Id = id });
        service.SetupGet(x => x.LastTotalCount).Returns(() => total);
        service.Setup(x => x.GetMembersAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<string?>()))
            .Returns(async (int page, int size, string? filter) =>
            {
                requests.Add((page, size, filter));
                if (page == 2 && pageTwoGate != null)
                    await pageTwoGate.Task;
                var matching = members.Where(m => string.IsNullOrWhiteSpace(filter) || m.LastName!.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
                total = matching.Count;
                return (IEnumerable<MemberRead>)matching.Skip((page - 1) * size).Take(size).ToList();
            });
    }

    [Fact]
    public void NextAndPrevious_LoadRequestedPagesAndRespectBoundaries()
    {
        var component = Render<MemberList>();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Find("tbody").TextContent));
        Assert.Equal((1, 20, (string?)null), Assert.Single(requests));
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.False(Button(component, "Next").HasAttribute("disabled"));
        Assert.Contains("Page 1 of 3", component.Find(".pagination-controls").TextContent);

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Find("tbody").TextContent));
        Assert.DoesNotContain("Member01", component.Find("tbody").TextContent);
        Assert.Equal((2, 20, (string?)null), requests.Last());
        Assert.Contains("Page 2 of 3", component.Find(".pagination-controls").TextContent);
        Assert.False(Button(component, "Previous").HasAttribute("disabled"));

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Contains("Member41", component.Find("tbody").TextContent));
        Assert.Equal((3, 20, (string?)null), requests.Last());
        Assert.True(Button(component, "Next").HasAttribute("disabled"));
        Assert.Contains("Page 3 of 3", component.Find(".pagination-controls").TextContent);

        Button(component, "Previous").Click();
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Find("tbody").TextContent));
        Assert.Equal((2, 20, (string?)null), requests.Last());
        Assert.False(Button(component, "Next").HasAttribute("disabled"));
        Button(component, "Previous").Click();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Find("tbody").TextContent));
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.Equal(new[] { 1, 2, 3, 2, 1 }, requests.Select(r => r.Page));
    }

    [Fact]
    public async Task NextPage_RendersReturnedMembersAfterRequestCompletes()
    {
        pageTwoGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var component = Render<MemberList>();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Find("tbody").TextContent));

        var click = Button(component, "Next").ClickAsync(new MouseEventArgs());
        component.WaitForAssertion(() => Assert.Equal((2, 20, (string?)null), requests.Last()));
        Assert.False(click.IsCompleted);
        Assert.Contains("Member01", component.Find("tbody").TextContent);
        Assert.DoesNotContain("Member21", component.Find("tbody").TextContent);

        pageTwoGate.SetResult();
        await click;
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Find("tbody").TextContent));
        Assert.DoesNotContain("Member01", component.Find("tbody").TextContent);
    }

    [Fact]
    public void SearchAndClear_ResetPageAndKeepFilterDuringNavigation()
    {
        var component = Render<MemberList>();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Markup));
        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Equal(2, requests.Last().Page));

        component.Find("#search-lastname-member").Input("Kossi");
        Button(component, "Search").Click();
        component.WaitForAssertion(() => Assert.Equal((1, 20, "Kossi"), requests.Last()));
        Assert.Contains("Member01", component.Find("tbody").TextContent);
        Assert.Contains("Page 1 of 2", component.Find(".pagination-controls").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Equal((2, 20, "Kossi"), requests.Last()));
        Assert.Contains("Member21", component.Find("tbody").TextContent);
        Assert.DoesNotContain("Member26", component.Find("tbody").TextContent);
        Assert.True(Button(component, "Next").HasAttribute("disabled"));

        Button(component, "Clear").Click();
        component.WaitForAssertion(() => Assert.Equal((1, 20, ""), requests.Last()));
        component.WaitForAssertion(() => Assert.Contains("Page 1 of 3", component.Find(".pagination-controls").TextContent));
        Assert.Contains("Member01", component.Find("tbody").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
    }

    [Fact]
    public void SinglePageSearch_DisablesBothNavigationButtons()
    {
        var component = Render<MemberList>();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Markup));
        component.Find("#search-lastname-member").Input("Other");
        Button(component, "Search").Click();
        component.WaitForAssertion(() => Assert.Contains("Member26", component.Find("tbody").TextContent));
        Assert.Equal((1, 20, "Other"), requests.Last());
        Assert.Contains("Page 1 of 1", component.Find(".pagination-controls").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.True(Button(component, "Next").HasAttribute("disabled"));
    }

    [Fact]
    public void EmptySearch_ShowsEmptyStateAndCanBeCleared()
    {
        var component = Render<MemberList>();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Markup));
        component.Find("#search-lastname-member").Input("missing");
        Button(component, "Search").Click();
        component.WaitForAssertion(() => Assert.Contains("No Results Found", component.Markup));
        Assert.Equal((1, 20, "missing"), requests.Last());
        Assert.Empty(component.FindAll(".pagination-controls"));

        Button(component, "Clear Search").Click();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Find("tbody").TextContent));
        Assert.Equal((1, 20, ""), requests.Last());
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<MemberList> component, string text) =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);
}