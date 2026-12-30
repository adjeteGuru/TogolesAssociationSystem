using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Web.Pages;
using Xunit;

namespace TogoleseSolidarity.Web.Tests.Components;

public class MembershipHistoryTests : BunitContext
{
    [Fact]
    public void ContributionHistory_ShowsCampaignAndRetainedBeneficiary()
    {
        Guid campaignId = Guid.NewGuid();
        var campaigns = new Mock<ICampaignService>();
        campaigns.Setup(s => s.GetAllOpenedCampaignsAsync()).ReturnsAsync([]);
        campaigns.Setup(s => s.GetAllClosedCampaignsAsync()).ReturnsAsync([
            new CampaignReadDto { Id = campaignId, CampaignName = "Memorial", BeneficiaryName = "Deceased Person", Status = Status.Closed }
        ]);
        Services.AddSingleton(campaigns.Object);

        var page = Render<MembershipItem>(parameters => parameters.Add(p => p.Membership, new ContributionReadDto
        {
            CampaignId = campaignId, Amount = 1500, PaymentStatus = PaymentStatus.Paid
        }));

        page.WaitForAssertion(() => Assert.Contains("Memorial", page.Markup));
        Assert.Contains("Deceased Person", page.Markup);
        Assert.Contains("15.00", page.Markup);
    }
}
