using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Security.Claims;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

[Authorize(Policy = "AdminPrivilege")]
public class CreateCampainComponent : ComponentBase, IAsyncDisposable
{
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = default!;
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] public IAlertService AlertService { get; set; } = default!;
    [Inject] public ICampaignService CampaignService { get; set; } = default!;
    [Inject] public IMemberService MemberService { get; set; } = default!;
    [Inject] public IJSRuntime? JSRuntime { get; set; }
    [Inject] public ILogger<CreateCampainComponent>? Logger { get; set; }

    private CancellationTokenSource _cts = new();

    public List<MemberRead> Members { get; private set; } = new();
    public CampaignToAddDto ContributionPurposeToAdd { get; private set; } = new();
    protected string SearchedFullName { get; set; } = string.Empty;
    public string AlertMessage { get; set; } = string.Empty;
    public bool IsAlertVisible { get; set; }
    public bool IsVisible { get; set; }
    protected bool IsSuccess { get; private set; }

    private readonly string? MemberFullName;
    private readonly string? ErrorMessage;
    private readonly string? SuccessMessage;

    protected bool IsSubmitting { get; private set; } = false;

    protected IEnumerable<MemberRead> FilteredMembers =>
        string.IsNullOrWhiteSpace(SearchedFullName)
            ? Members
            : Members.Where(m => !string.IsNullOrEmpty(m.FullName) &&
                                 m.FullName.Contains(SearchedFullName, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        // Reset alert state on initialization
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        AlertService.OnAlert += HandleAlert;
        _cts = new CancellationTokenSource();

        try
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user?.Identity?.IsAuthenticated != true)
            {
                NavigateToAccessDenied();
                return;
            }

            var isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
            var isAdmin = false;
            if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out var parsed))
            {
                isAdmin = parsed;
            }
            else if (user.IsInRole("Admin") || user.Claims.Any(c => string.Equals(c.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase) && c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                isAdmin = true;
            }

            if (!isAdmin)
            {
                NavigateToAccessDenied();
                return;
            }

            await LoadMembersAsync(_cts.Token).ConfigureAwait(false);
            Reset(invokeStateChanged: true);
        }
        catch (OperationCanceledException)
        {
            // cancelled - no-op
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "OnInitializedAsync failed");
            try { AlertService?.ShowAlert("Failed to initialize page."); } catch { }
        }
    }

    private void HandleAlert(string? message)
    {
        AlertMessage = message ?? string.Empty;
        IsAlertVisible = !string.IsNullOrWhiteSpace(message);
        InvokeAsync(StateHasChanged);
    }

    private async Task LoadMembersAsync(CancellationToken ct)
    {
        try
        {
            var members = await MemberService.GetAllExistingMembersAsync().ConfigureAwait(false);
            Members = members?.Where(m => m != null).Select(m => m!).ToList() ?? new List<MemberRead>();
        }
        catch (OperationCanceledException)
        {
            Logger?.LogDebug("LoadMembersAsync cancelled.");
            Members = new List<MemberRead>();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Failed to load members.");
            Members = [];
            try
            {
                AlertService?.ShowAlert("Unable to load members. Please try again later.");
                AlertMessage = "Unable to load members. Please try again later.";
                IsAlertVisible = true;
            }
            catch { }
        }
        finally
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task Submit()
    {
        if (IsSubmitting) return;
        IsSuccess = false;
        AlertMessage = string.Empty;
        IsAlertVisible = false;

        if (string.IsNullOrWhiteSpace(ContributionPurposeToAdd?.CampaignName))
        {
            AlertService?.ShowAlert("Purpose name is required.");
            AlertMessage = "Purpose name is required.";
            IsAlertVisible = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        IsSubmitting = true;
        try
        {
            if (string.IsNullOrWhiteSpace(ContributionPurposeToAdd.FullName) &&
                !string.IsNullOrWhiteSpace(SearchedFullName))
            {
                var match = Members.FirstOrDefault(m => !string.IsNullOrEmpty(m.FullName) &&
                                                        m.FullName.Equals(SearchedFullName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    ContributionPurposeToAdd.FullName = match.FullName;
            }

            var data = await CampaignService.CreateAsync(ContributionPurposeToAdd).ConfigureAwait(false);
            if (data == null)
            {
                if (string.IsNullOrWhiteSpace(AlertMessage))
                    AlertService?.ShowAlert("Campaign creation could not be confirmed. Check existing campaigns before retrying.");
                return;
            }

            AlertMessage = $"{ContributionPurposeToAdd.CampaignName} has been added successfully.";
            IsSuccess = true;
            IsAlertVisible = true;
            AlertService?.ShowAlert(AlertMessage);

            Reset(invokeStateChanged: false);

            await InvokeAsync(() => Navigation.NavigateTo("/contributionreport"));
        }
        catch (InvalidOperationException ex)
        {
            AlertMessage = ex.Message;
            IsAlertVisible = true;
            AlertService?.ShowAlert(AlertMessage);
        }
        catch (ArgumentException ex)
        {
            AlertMessage = ex.Message;
            IsAlertVisible = true;
            AlertService?.ShowAlert(AlertMessage);
        }
        catch (OperationCanceledException)
        {
            Logger?.LogInformation("Submit operation was cancelled.");
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Failed to create campaign.");
            try
            {
                AlertMessage = "Unable to add campaign. Please try again.";
                IsAlertVisible = true;
                AlertService?.ShowAlert(AlertMessage);
            }
            catch { }
        }
        finally
        {
            IsSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task GoBackToHome() => await JSRuntime.InvokeVoidAsync("history.back");

    protected async Task NavigateToHome()
    {
        if (JSRuntime is not null)
        {
            try { await JSRuntime.InvokeVoidAsync("history.back"); }
            catch { Navigation.NavigateTo("/"); }
        }
        else
        {
            Navigation.NavigateTo("/");
        }
    }

    private void Reset(bool invokeStateChanged = true)
    {
        ContributionPurposeToAdd = new CampaignToAddDto();
        IsSubmitting = false;
        SearchedFullName = string.Empty;
        IsAlertVisible = false;
        if (invokeStateChanged) StateHasChanged();
    }

    private void NavigateToAccessDenied()
    {
        try { _cts.Cancel(); } catch { }
        try { AlertService.OnAlert -= HandleAlert; } catch { }
        Navigation.NavigateTo("/accessdenied", replace: true);
    }

    public async ValueTask DisposeAsync()
    {
        try { AlertService.OnAlert -= HandleAlert; _cts?.Cancel(); } catch { }
        _cts?.Dispose();
        await Task.CompletedTask;
    }
}
