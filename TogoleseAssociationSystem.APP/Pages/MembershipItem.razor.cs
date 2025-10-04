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

    protected override void OnParametersSet()
    {
        if (string.IsNullOrEmpty(Membership.ContributionPurposeName) &&
            Membership.ContributionPurposeId != Guid.Empty &&
            ContributionPurposes is { Count: > 0 })
        {
            var purpose = ContributionPurposes.FirstOrDefault(cp => cp.Id == Membership.ContributionPurposeId);
            if (purpose?.PurposeName is not null)
            {
                Membership.ContributionPurposeName = purpose.PurposeName;
            }
        }
    }

    protected override async Task OnInitializedAsync()
    {
        ContributionPurposes = (await ContributionPurposeService.GetAllOpenedCampaignsAsync()).ToList();
    }

    //protected string? SelectedContributionPurposeName
    //{
    //    get => Membership.ContributionPurposeName;
    //    set => Membership.ContributionPurposeName = value ?? string.Empty;
    //}
}
