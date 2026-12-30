using System.Net;
using System.Text;
using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class EventCampaignTests : BunitContext
{
    [Fact]
    public void Settings_EnableEventsAndShowCreationLink()
    {
        var handler = new EventHandler();
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<CampaignSettings>();
        page.WaitForElement("#enable-events").Change(true);
        page.Find("button").Click();
        page.WaitForAssertion(() => Assert.True(handler.Enabled));
        Assert.Contains("Create event campaign", page.Markup);
    }

    [Fact]
    public void Settings_DisablingTakesEffectAfterSaving()
    {
        var handler = new EventHandler { Enabled = true };
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<CampaignSettings>();
        page.WaitForElement("#enable-events").Change(false);
        Assert.Contains("Create event campaign", page.Markup);
        page.Find("button").Click();
        page.WaitForAssertion(() => Assert.DoesNotContain("Create event campaign", page.Markup));
        Assert.False(handler.Enabled);
    }

    [Fact]
    public void EventForm_RequiresFeatureAndSubmitsWithoutMemberClaim()
    {
        var handler = new EventHandler { Enabled = true };
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<CreateEventCampaign>();
        page.WaitForElement("#event-name").Change("Independence celebration");
        page.Find("#event-description").Change("Association event");
        page.Find("#event-amount").Change("15");
        page.Find("#event-date").Change(DateTime.Today.AddDays(10).ToString("yyyy-MM-dd"));
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.NotNull(handler.Campaign));
        using var json = JsonDocument.Parse(handler.Campaign!);
        Assert.Equal(2, json.RootElement.GetProperty("claimType").GetInt32());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("fullName").ValueKind);
        Assert.Equal(15, json.RootElement.GetProperty("amount").GetDecimal());
    }

    [Fact]
    public void EventForm_WhenDisabled_DoesNotShowCreationForm()
    {
        Services.AddSingleton(new HttpClient(new EventHandler()) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<CreateEventCampaign>();
        page.WaitForAssertion(() => Assert.Contains("Event campaigns are disabled", page.Markup));
        Assert.Empty(page.FindAll("form"));
    }

    [Fact]
    public void EventForm_CancelReturnsToCampaignSettings()
    {
        Services.AddSingleton(new HttpClient(new EventHandler { Enabled = true }) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<CreateEventCampaign>();
        page.WaitForElement("#event-name");
        page.Find("button[type=button]").Click();
        Assert.EndsWith("/campaign-settings", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    public void EventContribution_ShowsManualPaymentInsteadOfProcessingOnline()
    {
        Guid campaignId = Guid.NewGuid();
        var campaigns = new Mock<ICampaignService>();
        campaigns.Setup(c => c.GetAllOpenedCampaignsAsync()).ReturnsAsync(
            [new CampaignReadDto { Id = campaignId, CampaignName = "Celebration", ClaimType = ClaimType.Event, Amount = 15.50m }]);
        Services.AddSingleton(campaigns.Object);
        Services.AddSingleton(Mock.Of<IMembershipService>());
        Services.AddSingleton(Mock.Of<IMemberService>());
        Services.AddSingleton<IAlertService>(new AlertService());

        var page = Render<CreateMembership>();
        page.WaitForElement("#campaign").Change(campaignId.ToString());
        page.WaitForAssertion(() => Assert.Contains("event payments are recorded manually", page.Markup));
        Assert.True(page.Find("button[type=submit]").HasAttribute("disabled"));
        Assert.Equal("15.50", page.Find("#amount").GetAttribute("value"));
    }

    private sealed class EventHandler : HttpMessageHandler
    {
        public bool Enabled { get; set; }
        public string? Campaign { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post)
            {
                Campaign = await request.Content!.ReadAsStringAsync(cancellationToken);
                return new HttpResponseMessage(HttpStatusCode.Created);
            }
            if (request.Method == HttpMethod.Put)
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                Enabled = json.RootElement.GetProperty("enabled").GetBoolean();
            }
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"{{\"enabled\":{Enabled.ToString().ToLowerInvariant()}}}", Encoding.UTF8, "application/json")
            };
        }
    }
}
