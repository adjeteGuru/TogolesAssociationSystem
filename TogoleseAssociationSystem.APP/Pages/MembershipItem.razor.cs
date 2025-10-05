using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MembershipItemComponent : ComponentBase
{
    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;

    [Parameter]
    public MembershipContributionReadDto Membership { get; set; } = new();

    public List<ContributionPurposeReadDto> ContributionPurposes { get; set; } = new();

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
        if (string.IsNullOrEmpty(Membership.ContributionPurposeName) &&
            Membership.ContributionPurposeId != Guid.Empty)
        {
            var purpose = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.ContributionPurposeId);
            if (purpose?.PurposeName is not null)
            {
                Membership.ContributionPurposeName = purpose.PurposeName;
                return;
            }

            var closedCampaigns = await ContributionPurposeService.GetAllClosedCampaignsAsync();
            var selectedClosedCampaign = closedCampaigns.FirstOrDefault(cp => cp.Id == Membership.ContributionPurposeId);
            if (selectedClosedCampaign?.PurposeName is not null)
            {
                Membership.ContributionPurposeName = selectedClosedCampaign.PurposeName;
                ContributionPurposes.Add(selectedClosedCampaign); // Optionally cache for future lookups
            }
        }
    }
}
