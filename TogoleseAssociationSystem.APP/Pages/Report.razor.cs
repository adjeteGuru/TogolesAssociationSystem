using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class ReportComponent : ComponentBase, IDisposable
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public AdminState AdminState { get; set; }

    //[Inject]
    //public AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; } = Enumerable.Empty<ContributionPurposeReadDto>();

    protected decimal TotalCount { get; private set; } = 0;

    protected ContributionPurposeReadDto? confirmModalCampaign;

    //protected bool IsAdmin { get; private set; } = false;
    private bool isAdmin = false;
    // Handler method used for subscribing/unsubscribing
    private void AdminStateOnChange()
    {
        // Update local flag and request UI refresh
        isAdmin = AdminState.IsAdmin;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            AdminState.OnChange += AdminStateOnChange;

            isAdmin = AdminState.IsAdmin;
            //var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            //var user = authState.User;
            //var firstName = user.Claims.FirstOrDefault(c => c.Type == "given_name")?.Value;
            //var lastName = user.Claims.FirstOrDefault(c => c.Type == "family_name")?.Value;
            //var name = user.Claims.FirstOrDefault(c => c.Type == "name")?.Value;
            //string? firstName = null;
            //string? lastName = null;

            //if (!string.IsNullOrWhiteSpace(name))
            //{
            //    var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            //    if (parts.Length > 0) firstName = parts[0];
            //    if (parts.Length > 1) lastName = string.Join(' ', parts.Skip(1));
            //}

            //Guid? memberId = null;
            //if (!string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName))
            //{
            //    memberId = await MemberService.CheckExistingMemberByNameAsync(firstName, lastName);
            //}

            //if (!memberId.HasValue)
            //{
            //    Navigation.NavigateTo("/accessdenied", replace: true);
            //    return;
            //}

            //var resolvedMember = await MemberService.GetMemberByIdAsync(memberId.Value);
            //IsAdmin = resolvedMember?.IsAdmin == true;

            // set shared state and subscribe to changes
            //AdminState.SetIsAdmin(IsAdmin);
            //AdminState.OnChange += HandleAdminStateChanged; // subscribe

            ContributionPurposes = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
        }
        catch
        {
            isAdmin = false;
        }

        CalculateTotalContribution();
        StateHasChanged();
    }

    //private void HandleAdminStateChanged()
    //{
    //    // Ensure we update UI on the synchronization context
    //    InvokeAsync(() =>
    //    {
    //        IsAdmin = AdminState.IsAdmin;
    //        StateHasChanged();
    //    });
    //}

    //public void Dispose()
    //{
    //    // unsubscribe to avoid memory leaks
    //    AdminState.OnChange -= HandleAdminStateChanged;
    //}

    // only admin can perform this --navigate to access denied page
    public async Task ClosePurpose(Guid id)
    {
        if (!isAdmin)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }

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

        CalculateTotalContribution();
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

    // only admin can perform this --navigate to access denied page
    protected void NavigateToAddContributionPurpose()
    {
        if (!isAdmin)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }

        Navigation.NavigateTo("/campaincreate");
    }

    protected void NavigateToUnpaidCampaignHistory()
    {
        Navigation.NavigateTo("/unpaid-campaign-history");
    }

    protected bool showConfirmModal;
    protected string? confirmPurposeName;
    protected Func<Task>? confirmAction;

    protected void PromptClosePurpose(ContributionPurposeReadDto purpose, Func<Task> action)
    {
        // If user is not admin, redirect to access denied
        if (!isAdmin)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }

        // Try to read a friendly name for display; fallback to null/placeholder
        try
        {
            var prop = purpose?.GetType().GetProperty("PurposeName");
            confirmPurposeName = prop?.GetValue(purpose)?.ToString() ?? "selected";
        }
        catch
        {
            confirmPurposeName = "selected";
        }

        confirmAction = action;
        showConfirmModal = true;
    }

    protected async Task ConfirmModalYes()
    {
        if (confirmAction != null)
        {
            await confirmAction();
        }
        CloseConfirmModal();
    }

    protected void CloseConfirmModal()
    {
        showConfirmModal = false;
        confirmAction = null;
        confirmPurposeName = null;
        StateHasChanged();
    }

    public void Dispose()
    {
        try
        {
            AdminState.OnChange -= AdminStateOnChange;
        }
        catch
        {
            // Ignore if AdminState is null or OnChange not present; defensive.
        }
    }
}
