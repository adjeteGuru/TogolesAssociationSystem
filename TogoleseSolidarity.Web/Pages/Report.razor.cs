using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class ReportComponent : ComponentBase, IDisposable
{
    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; } = default!;

    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    // Cancellation token source to cancel background loads when disposing
    private readonly CancellationTokenSource _cts = new();

    public IEnumerable<CampaignReadDto> ContributionPurposes { get; set; } = Enumerable.Empty<CampaignReadDto>();

    protected decimal TotalCount { get; private set; } = 0m;

    // UI confirmation modal state
    protected bool showConfirmModal;
    protected string? confirmPurposeName;
    protected Func<Task>? confirmAction;
    private bool isAdmin;

    protected override async Task OnInitializedAsync()
    {

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        var isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;

        if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out var parsed))
        {
            isAdmin = parsed;
        }

        // Load campaigns once during initialization
        await LoadContributionPurposesAsync(_cts.Token);
    }

    private async Task LoadContributionPurposesAsync(CancellationToken cancellationToken)
    {
        try
        {
            var items = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
            if (!cancellationToken.IsCancellationRequested)
            {
                ContributionPurposes = items ?? Enumerable.Empty<CampaignReadDto>();
            }
        }
        catch
        {
            ContributionPurposes = Enumerable.Empty<CampaignReadDto>();
        }

        CalculateTotalContribution();
        // If called outside lifecycle flow, ensure UI update
        if (!cancellationToken.IsCancellationRequested)
        {
            _ = InvokeAsync(StateHasChanged);
        }
    }

    // Helper to check admin and redirect to access denied if not admin
    private bool EnsureAdminOrRedirect()
    {
        if (!isAdmin)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return false;
        }

        return true;
    }

    private async Task CloseCampaignAsync(Guid id, CancellationToken cancellationToken)
    {
        var purpose = ContributionPurposes.FirstOrDefault(p => p.Id == id);
        if (purpose is null)
            return;

        var dto = new CampaignToUpdateDto
        {
            Id = purpose.Id,
            CampaignName = purpose.CampaignName,
            Description = purpose.Description
        };

        try
        {
            await ContributionPurposeService.CloseCampaignAsync(dto);
        }
        catch
        {
            // Intentionally swallow; UI will simply refresh to current state
        }

        if (!cancellationToken.IsCancellationRequested)
        {
            await LoadContributionPurposesAsync(cancellationToken);
        }
    }

    public async Task CloseCampaign(Guid id)
    {
        if (!EnsureAdminOrRedirect())
            return;

        await CloseCampaignAsync(id, _cts.Token);
    }

    public void ViewPurpose(Guid id)
    {
        Navigation.NavigateTo($"/campaigndetail/{id}/edit");
    }

    protected void CalculateTotalContribution()
    {
        try
        {
            TotalCount = ContributionPurposes
                .Where(p => p.Contributions != null)
                .SelectMany(p => p.Contributions ?? Enumerable.Empty<ContributionReadDto>())
                .Sum(c => c?.Amount ?? 0m);
        }
        catch
        {
            TotalCount = 0m;
        }
    }

    protected void NavigateToAddContributionPurpose()
    {
        if (!EnsureAdminOrRedirect())
            return;

        Navigation.NavigateTo("/campaincreate");
    }

    protected void NavigateToUnpaidCampaignHistory()
    {
        Navigation.NavigateTo("/unpaid-campaign-history");
    }

    protected void PromptClosePurpose(CampaignReadDto purpose, Func<Task>? action = null)
    {
        // Ensure admin first
        if (!EnsureAdminOrRedirect())
            return;

        // Safely read purpose name without reflection
        confirmPurposeName = purpose?.CampaignName ?? "selected";

        // If caller passed an action, prefer it; otherwise wire to internal ClosePurposeAsync
        if (action != null)
        {
            confirmAction = action;
        }
        else if (purpose != null)
        {
            confirmAction = () => CloseCampaignAsync(purpose.Id, _cts.Token);
        }
        else
        {
            confirmAction = null;
        }

        showConfirmModal = true;
    }

    protected async Task ConfirmModalYes()
    {
        if (confirmAction != null)
        {
            try
            {
                await confirmAction();
            }
            catch
            {
                // ignore exceptions from confirm action to avoid breaking modal flow
            }
        }

        CloseConfirmModal();
    }

    protected void CloseConfirmModal()
    {
        showConfirmModal = false;
        confirmAction = null;
        confirmPurposeName = null;
    }
    
    protected string GetCampaignDuration(CampaignReadDto campaign)
    {
        if (campaign == null) return "Unknown";
        
        var endDate = campaign.EndDate ?? DateTime.Now;
        var duration = endDate - campaign.StartDate;
        
        if (duration.TotalDays < 1)
        {
            return "Less than a day";
        }
        else if (duration.TotalDays < 30)
        {
            return $"{(int)duration.TotalDays} day{(duration.TotalDays > 1 ? "s" : "")}";
        }
        else if (duration.TotalDays < 365)
        {
            var months = (int)(duration.TotalDays / 30);
            return $"{months} month{(months > 1 ? "s" : "")}";
        }
        else
        {
            var years = (int)(duration.TotalDays / 365);
            return $"{years} year{(years > 1 ? "s" : "")}";
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
        GC.SuppressFinalize(this);
    }
}
