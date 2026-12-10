using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class ClosedCampaignHistoryComponent : ComponentBase
{
    [Inject]
    public required ICampaignService CampaignService { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;
    // total collected across all closed campaigns (computed after load)
    protected decimal TotalCount { get; private set; } = 0m;

    // null => loading, empty list => loaded but no campaigns
    protected List<CampaignReadDto>? ClosedCampaigns { get; set; }
    protected int CampaignsPerPage { get; } = 20;
    protected int CurrentPage { get; private set; } = 1;
    protected int TotalPages => Math.Max(1, (int)Math.Ceiling((ClosedCampaigns?.Count ?? 0) / (double)CampaignsPerPage));
    protected IEnumerable<CampaignReadDto> CurrentCampaigns => (ClosedCampaigns ?? [])
        .OrderByDescending(campaign => campaign.StartDate)
        .Skip((CurrentPage - 1) * CampaignsPerPage)
        .Take(CampaignsPerPage);

    protected string? ErrorMessage { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await LoadClosedCampaignsAsync();
    }

    protected void NavigateToDetails(Guid id)
    {
        Navigation.NavigateTo($"/campaigndetail/{id}/edit");
    }

    protected void GoToPage(int page)
    {
        if (page >= 1 && page <= TotalPages)
        {
            CurrentPage = page;
        }
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    private async Task LoadClosedCampaignsAsync()
    {
        try
        {
            ErrorMessage = null;
            ClosedCampaigns = (await CampaignService.GetAllClosedCampaignsAsync())?.ToList() ?? new List<CampaignReadDto>();
            CurrentPage = Math.Min(CurrentPage, TotalPages);

            // compute overall total collected across all closed campaigns
            TotalCount = ClosedCampaigns.Sum(c => c.TotalContributions);
        }
        catch (Exception ex)
        {
            ClosedCampaigns = new List<CampaignReadDto>();
            ErrorMessage = ex.Message;
            TotalCount = 0m;
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
        }
    }
}
