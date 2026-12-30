using System.Net;
using System.Net.Http.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class AdministratorManagementPaginationTests : BunitContext
{
    private readonly PaginationHandler handler = new();

    public AdministratorManagementPaginationTests()
    {
        Services.AddSingleton(TestCommunitySettings.Togo());
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
    }

    [Fact]
    public void NextAndPrevious_LoadRequestedPagesAndRespectBoundaries()
    {
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Single(handler.Requests));
        Button(component, "Add administrator").Click();
        Assert.Contains("Member01", component.Find(".admin-list:last-of-type").TextContent);
        Assert.Equal((1, ""), handler.Requests[0]);
        Assert.Contains("Page 1 of 3", component.Find(".admin-pagination").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.False(Button(component, "Next").HasAttribute("disabled"));

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Markup));
        Assert.DoesNotContain("Member01", component.Markup);
        Assert.Equal((2, ""), handler.Requests.Last());
        Assert.Contains("Page 2 of 3", component.Find(".admin-pagination").TextContent);
        Assert.False(Button(component, "Previous").HasAttribute("disabled"));

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Contains("Member41", component.Markup));
        Assert.Equal((3, ""), handler.Requests.Last());
        Assert.True(Button(component, "Next").HasAttribute("disabled"));

        Button(component, "Previous").Click();
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Markup));
        Assert.Equal((2, ""), handler.Requests.Last());
        Assert.False(Button(component, "Next").HasAttribute("disabled"));
        Button(component, "Previous").Click();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Markup));
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.Equal(new[] { 1, 2, 3, 2, 1 }, handler.Requests.Select(r => r.Page));
    }

    [Fact]
    public async Task NextPage_DisablesNavigationUntilRequestedDataArrives()
    {
        handler.PageTwoGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Single(handler.Requests));
        Button(component, "Add administrator").Click();

        var click = Button(component, "Next").ClickAsync(new MouseEventArgs());
        component.WaitForAssertion(() => Assert.Equal((2, ""), handler.Requests.Last()));
        Assert.False(click.IsCompleted);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.True(Button(component, "Next").HasAttribute("disabled"));
        Assert.Contains("Member01", component.Markup);
        Assert.DoesNotContain("Member21", component.Markup);

        handler.PageTwoGate.SetResult();
        await click;
        component.WaitForAssertion(() => Assert.Contains("Member21", component.Markup));
        Assert.False(Button(component, "Previous").HasAttribute("disabled"));
        Assert.False(Button(component, "Next").HasAttribute("disabled"));
    }

    [Fact]
    public void Search_ResetsPageAndRetainsEscapedFilterOnNextAndPrevious()
    {
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Single(handler.Requests));
        Button(component, "Add administrator").Click();
        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Equal((2, ""), handler.Requests.Last()));

        component.Find("#admin-member-search").Change("  Bob + Smith  ");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Equal((1, "Bob + Smith"), handler.Requests.Last()));
        Assert.Contains("search=Bob%20%2B%20Smith", handler.LastRawQuery);
        Assert.Contains("Match01", component.Markup);
        Assert.DoesNotContain("Member21", component.Markup);
        Assert.Contains("Page 1 of 2", component.Find(".admin-pagination").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));

        Button(component, "Next").Click();
        component.WaitForAssertion(() => Assert.Contains("Match21", component.Markup));
        Assert.Equal((2, "Bob + Smith"), handler.Requests.Last());
        Assert.True(Button(component, "Next").HasAttribute("disabled"));
        Button(component, "Previous").Click();
        component.WaitForAssertion(() => Assert.Contains("Match01", component.Markup));
        Assert.Equal((1, "Bob + Smith"), handler.Requests.Last());
    }

    [Fact]
    public void SinglePageSearch_DisablesBothNavigationButtons()
    {
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Single(handler.Requests));
        Button(component, "Add administrator").Click();
        component.Find("#admin-member-search").Change("single");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Equal((1, "single"), handler.Requests.Last()));
        Assert.Contains("Member01", component.Markup);
        Assert.DoesNotContain("Member02", component.Markup);
        Assert.Contains("Page 1 of 1", component.Find(".admin-pagination").TextContent);
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
        Assert.True(Button(component, "Next").HasAttribute("disabled"));
    }

    [Fact]
    public void EmptySearch_ShowsNoMembersAndNewSearchRestoresFirstPage()
    {
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Single(handler.Requests));
        Button(component, "Add administrator").Click();
        component.Find("#admin-member-search").Change("missing");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Contains("No members found.", component.Markup));
        Assert.Equal((1, "missing"), handler.Requests.Last());
        Assert.Empty(component.FindAll(".admin-pagination"));

        component.Find("#admin-member-search").Change("");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Contains("Member01", component.Markup));
        Assert.Equal((1, ""), handler.Requests.Last());
        Assert.True(Button(component, "Previous").HasAttribute("disabled"));
    }

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<AdministratorManagement> component, string text) =>
        component.FindAll("button").Single(button => button.TextContent.Trim() == text);

    private sealed class PaginationHandler : HttpMessageHandler
    {
        public List<(int Page, string Search)> Requests { get; } = [];
        public string LastRawQuery { get; private set; } = "";
        public TaskCompletionSource? PageTwoGate { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (!request.RequestUri!.AbsolutePath.EndsWith("/members"))
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(Array.Empty<object>()) };

            LastRawQuery = request.RequestUri.Query;
            var query = LastRawQuery.TrimStart('?').Split('&')
                .Select(part => part.Split('=', 2))
                .ToDictionary(part => part[0], part => Uri.UnescapeDataString(part[1].Replace('+', ' ')));
            var page = int.Parse(query["page"]);
            var search = query["search"];
            Requests.Add((page, search));
            if (page == 2 && PageTwoGate != null)
                await PageTwoGate.Task;
            var count = search == "missing" ? 0 : search == "single" ? 1 : search == "Bob + Smith" ? 21 : 45;
            var prefix = search == "Bob + Smith" ? "Match" : "Member";
            var members = Enumerable.Range(1, count).Skip((page - 1) * 20).Take(20)
                .Select(i => new { id = Guid.NewGuid(), firstName = $"{prefix}{i:00}", lastName = "Example", email = $"member{i}@example.test", isAdmin = false });
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new { members, totalCount = count, page, pageSize = 20 })
            };
        }
    }
}