using System.Net;
using System.Net.Http.Json;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class DeathCampaignContactTests : BunitContext
{
    [Fact]
    public void ContactPage_ShowsContactAndRequiresBothConfirmations()
    {
        Guid campaignId = Guid.NewGuid();
        var handler = new ContactHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                CampaignName = "Memorial", MemberFirstName = "A", MemberLastName = "Member",
                NextOfKinName = "Family Member", NextOfKinContact = "contact-value", CampaignClosed = true
            })
        });
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });

        var page = Render<DeathCampaignContact>(parameters => parameters.Add(p => p.Id, campaignId));

        page.WaitForAssertion(() => Assert.Contains("Family Member", page.Markup));
        Assert.Contains("contact-value", page.Markup);
        Assert.Contains("Closed", page.Markup);
        Assert.Contains("Permanent deletion cannot be undone", page.Markup);
        Assert.True(page.Find("button.btn-danger").HasAttribute("disabled"));
        page.Find("#family-settled").Change(true);
        Assert.True(page.Find("button.btn-danger").HasAttribute("disabled"));
        page.Find("#confirm-deletion").Change(true);
        Assert.False(page.Find("button.btn-danger").HasAttribute("disabled"));
        Assert.Equal($"/api/v1/campaigns/{campaignId}/next-of-kin", handler.RequestPath);
    }

    [Fact]
    public void OpenCampaign_CannotBeDeleted()
    {
        Services.AddSingleton(new HttpClient(new ContactHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new { CampaignName = "Memorial", CampaignClosed = false })
        })) { BaseAddress = new Uri("https://example.test/") });

        var page = Render<DeathCampaignContact>(parameters => parameters.Add(p => p.Id, Guid.NewGuid()));
        page.WaitForAssertion(() => Assert.Contains("only after all death campaigns for the member are closed", page.Markup));
        Assert.Empty(page.FindAll("button.btn-danger"));
    }

    [Fact]
    public void ConfirmedDeletion_RemovesContactFromThePage()
    {
        var handler = new ContactHandler(request => request.Method == HttpMethod.Post
            ? new HttpResponseMessage(HttpStatusCode.NoContent)
            : new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    CampaignName = "Memorial", MemberFirstName = "A", MemberLastName = "Member",
                    NextOfKinName = "Family Member", NextOfKinContact = "contact-value", CampaignClosed = true
                })
            });
        Services.AddSingleton(new HttpClient(handler) { BaseAddress = new Uri("https://example.test/") });
        var page = Render<DeathCampaignContact>(parameters => parameters.Add(p => p.Id, Guid.NewGuid()));
        page.WaitForAssertion(() => Assert.Contains("Family Member", page.Markup));
        page.Find("#family-settled").Change(true);
        page.Find("#confirm-deletion").Change(true);
        page.Find("button.btn-danger").Click();

        page.WaitForAssertion(() => Assert.Contains("removed from the application database", page.Markup));
        Assert.DoesNotContain("contact-value", page.Markup);
        Assert.EndsWith("/delete-deceased-member", handler.RequestPath);
    }

    [Fact]
    public void ContactPage_ShowsMissingRecordWithoutInventingContact()
    {
        Services.AddSingleton(new HttpClient(new ContactHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound)))
        {
            BaseAddress = new Uri("https://example.test/")
        });

        var page = Render<DeathCampaignContact>(parameters => parameters.Add(p => p.Id, Guid.NewGuid()));

        page.WaitForAssertion(() => Assert.Contains("No next-of-kin record is available", page.Markup));
        Assert.NotEmpty(page.FindAll("button"));
    }

    private sealed class ContactHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public string? RequestPath { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestPath = request.RequestUri?.AbsolutePath;
            return Task.FromResult(respond(request));
        }
    }
}
