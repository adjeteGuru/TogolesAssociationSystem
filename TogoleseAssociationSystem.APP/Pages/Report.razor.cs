using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class ReportComponent : ComponentBase
{
    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; }

    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; } = Enumerable.Empty<ContributionPurposeReadDto>();
    public ContributionPurposeReadDto? ActiveContributionPurpose { get; set; }

    protected decimal TotalCount { get; private set; } = 0;

    protected override async Task OnInitializedAsync()
    {
        ContributionPurposes = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
    }

    public async Task ClosePurpose(Guid id)
    {
        var purpose = ContributionPurposes.FirstOrDefault(p => p.Id == id);
        if (purpose is null)
            return;

        var dto = new ContributionPurposeToUpdateDto
        {
            Id = purpose.Id,
            PurposeName = purpose.PurposeName,
            Description = purpose.Description,
            Status = purpose.Status
        };

        await ContributionPurposeService.CloseCampaignAsync(dto);
        ContributionPurposes = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
        StateHasChanged();
    }

    public void ViewPurpose(Guid id)
    {
        Navigation.NavigateTo($"/campaigndetail/{id}/edit");
    }

    protected void CalculateTotalContribution()
    {
        TotalCount = ContributionPurposes
            .Where(p => p.Contributions != null)
            .SelectMany(p => p.Contributions!)
            .Sum(c => (decimal)c.Amount);
    }

    protected void NavigateToAddContributionPurpose()
    {
        Navigation.NavigateTo("/campaincreate");
    }

    protected void NavigateToUnpaidCampaignHistory()
    {
        Navigation.NavigateTo("/unpaid-campaign-history");
    }
}
