using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class ReportComponent : ComponentBase, IDisposable
{
    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; } = default!;
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public AdminState AdminState { get; set; } = default!;

    // Cancellation token source to cancel background loads when disposing
    private readonly CancellationTokenSource _cts = new();

    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; } = Enumerable.Empty<ContributionPurposeReadDto>();

    protected decimal TotalCount { get; private set; } = 0m;

    // UI confirmation modal state
    protected bool showConfirmModal;
    protected string? confirmPurposeName;
    protected Func<Task>? confirmAction;
    private bool isAdmin;

    // Handler used to receive AdminState changes
    private void AdminStateOnChange()
    {
        isAdmin = AdminState?.IsAdmin ?? false;
        // Ensure UI updates on the synchronization context used by Blazor
        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnInitializedAsync()
    {
        // Subscribe to admin state changes (defensive - ensure AdminState not null)
        if (AdminState != null)
        {
            AdminState.OnChange += AdminStateOnChange;
            isAdmin = AdminState.IsAdmin;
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
                ContributionPurposes = items ?? Enumerable.Empty<ContributionPurposeReadDto>();
            }
        }
        catch
        {
            ContributionPurposes = Enumerable.Empty<ContributionPurposeReadDto>();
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

        var dto = new ContributionPurposeToUpdateDto
        {
            Id = purpose.Id,
            PurposeName = purpose.PurposeName,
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
                .SelectMany(p => p.Contributions ?? Enumerable.Empty<MembershipContributionReadDto>())
                .Sum(c => (decimal)(c?.Amount ?? 0m));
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

    protected void PromptClosePurpose(ContributionPurposeReadDto purpose, Func<Task>? action = null)
    {
        // Ensure admin first
        if (!EnsureAdminOrRedirect())
            return;

        // Safely read purpose name without reflection
        confirmPurposeName = purpose?.PurposeName ?? "selected";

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
        _ = InvokeAsync(StateHasChanged);
    }

    public void Dispose()
    {
        // Unsubscribe safely and cancel ongoing work
        try
        {
            if (AdminState != null)
            {
                AdminState.OnChange -= AdminStateOnChange;
            }
        }
        catch
        {
            // ignore unsubscribe errors
        }

        try
        {
            _cts.Cancel();
            _cts.Dispose();
        }
        catch
        {
            // ignore cancellation errors
        }
    }
}
