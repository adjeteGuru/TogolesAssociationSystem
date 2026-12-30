using System.Net;
using System.Text;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class AdministratorManagementTests : BunitContext
{
    public AdministratorManagementTests() => Services.AddSingleton(TestCommunitySettings.Togo());

    [Fact]
    public void SearchAndGrant_RequiresConfirmationAndRefreshesLists()
    {
        var handler = new AdminHandler();
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Contains("Alice Admin", component.Markup));
        component.FindAll("button").Single(b => b.TextContent.Contains("Add administrator")).Click();
        Assert.Contains("Bob Member", component.Markup);

        component.Find("#admin-member-search").Change("bob@example.test");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Contains("search=bob%40example.test", handler.LastSearch));
        component.FindAll("button").Single(b => b.TextContent.Contains("Grant access")).Click();
        Assert.Contains("Grant administrator access to", component.Markup);
        Assert.Equal(0, handler.Updates);
        component.FindAll("button").Single(b => b.TextContent.Contains("Confirm")).Click();
        component.WaitForAssertion(() => Assert.Equal(1, handler.Updates));
        component.WaitForAssertion(() => Assert.Contains("Administrator access granted", component.Markup));
    }

    [Fact]
    public void Revoke_RequiresConfirmationAndUsesSelectedAdministrator()
    {
        var handler = new AdminHandler();
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var component = Render<AdministratorManagement>();
        component.WaitForAssertion(() => Assert.Contains("Alice Admin", component.Markup));
        component.FindAll("button").Single(b => b.TextContent.Contains("Revoke")).Click();
        Assert.Contains("Revoke administrator access from", component.Markup);
        Assert.Equal(0, handler.Updates);
        component.FindAll("button").Single(b => b.TextContent.Contains("Confirm")).Click();
        component.WaitForAssertion(() => Assert.Equal(1, handler.Updates));
        Assert.Equal("/api/v1/administrators/11111111-1111-1111-1111-111111111111", handler.LastUpdatePath);
        Assert.Contains("false", handler.LastUpdateBody);
    }

    private sealed class AdminHandler : HttpMessageHandler
    {
        public int Updates { get; private set; }
        public string LastSearch { get; private set; } = "";
        public string LastUpdatePath { get; private set; } = "";
        public string LastUpdateBody { get; private set; } = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Put)
            {
                Updates++;
            LastUpdatePath = request.RequestUri!.AbsolutePath;
            LastUpdateBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.NoContent);
            }
            bool search = request.RequestUri!.AbsolutePath.EndsWith("/members");
            if (search) LastSearch = request.RequestUri.Query;
            string json = search
                ? "{\"$id\":\"1\",\"members\":{\"$id\":\"2\",\"$values\":[{\"$id\":\"3\",\"id\":\"22222222-2222-2222-2222-222222222222\",\"firstName\":\"Bob\",\"lastName\":\"Member\",\"email\":\"bob@example.test\",\"isAdmin\":false}]},\"totalCount\":1,\"page\":1,\"pageSize\":20}"
                : "{\"$id\":\"1\",\"$values\":[{\"$id\":\"2\",\"id\":\"11111111-1111-1111-1111-111111111111\",\"firstName\":\"Alice\",\"lastName\":\"Admin\",\"email\":\"alice@example.test\",\"isAdmin\":true}]}";
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}