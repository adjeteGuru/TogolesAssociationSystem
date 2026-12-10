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
        IEnumerable<CampaignReadDto> openedCampaigns = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
        IEnumerable<CampaignReadDto> closedCampaigns = await ContributionPurposeService.GetAllClosedCampaignsAsync();
        ContributionPurposes = openedCampaigns
            .Concat(closedCampaigns)
            .GroupBy(campaign => campaign.Id)
            .Select(group => group.First())
            .ToList();
        await SetContributionPurposeNameAsync();
    }

    protected string GetCampaignRowClass()
    {
        CampaignReadDto? campaign = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.CampaignId);
        return campaign?.Status switch
        {
            Status.Closed => "membership-row-closed",
            Status.Opened => "membership-row-opened",
            _ => string.Empty
        };
    }

    protected string GetCampaignStatusClass()
    {
        CampaignReadDto? campaign = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.CampaignId);
        return campaign?.Status switch
        {
            Status.Closed => "badge bg-danger-subtle text-danger",
            Status.Opened => "badge bg-primary-subtle text-primary",
            _ => "badge bg-secondary-subtle text-secondary"
        };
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

            var selectedClosedCampaign = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.CampaignId && cp.Status == Status.Closed);
            if (selectedClosedCampaign?.CampaignName is not null)
            {
                Membership.CampaignName = selectedClosedCampaign.CampaignName;
            }
        }
    }
}
