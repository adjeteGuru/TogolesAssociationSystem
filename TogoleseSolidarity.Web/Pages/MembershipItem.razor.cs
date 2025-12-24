using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class MembershipItemComponent : ComponentBase
{
    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    [Parameter]
    public ContributionReadDto Membership { get; set; } = new();

    public List<CampaignReadDto> ContributionPurposes { get; set; } = new();

    protected override async Task OnInitializedAsync()
    {
        ContributionPurposes = (await ContributionPurposeService.GetAllOpenedCampaignsAsync()).ToList();
        await SetContributionPurposeNameAsync();
    }

    protected override async Task OnParametersSetAsync()
    {
        await SetContributionPurposeNameAsync();
    }

    private async Task SetContributionPurposeNameAsync()
    {
        if (string.IsNullOrEmpty(Membership.CampaignName) &&
            Membership.CampaignId != Guid.Empty)
        {
            var purpose = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.CampaignId);
            if (purpose?.CampaignName is not null)
            {
                Membership.CampaignName = purpose.CampaignName;
                return;
            }

            var closedCampaigns = await ContributionPurposeService.GetAllClosedCampaignsAsync();
            var selectedClosedCampaign = closedCampaigns.FirstOrDefault(cp => cp.Id == Membership.CampaignId);
            if (selectedClosedCampaign?.CampaignName is not null)
            {
                Membership.CampaignName = selectedClosedCampaign.CampaignName;
                ContributionPurposes.Add(selectedClosedCampaign); // Optionally cache for future lookups
            }
        }
    }
}
