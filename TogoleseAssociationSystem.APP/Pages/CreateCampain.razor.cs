using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateCampainComponent : ComponentBase, IAsyncDisposable
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Inject]
    public ICampaignService CampaignService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public IJSRuntime? JSRuntime { get; set; }

    [Inject]
    public ILogger<CreateCampainComponent>? Logger { get; set; }

    private CancellationTokenSource _cts = new();

    public List<MemberRead> Members { get; private set; } = new();
    public ContributionPurposeToAddDto ContributionPurposeToAdd { get; private set; } = new();
    protected string SearchedFullName { get; set; } = string.Empty;
    public string AlertMessage { get; private set; } = string.Empty;
    public bool IsAlertVisible { get; private set; }
    public bool IsVisible { get; private set; }

    private string? MemberFullName;
    private string? ErrorMessage;
    private string? SuccessMessage;

    protected bool IsSubmitting { get; private set; } = false;

    protected IEnumerable<MemberRead> FilteredMembers =>
        string.IsNullOrWhiteSpace(SearchedFullName)
            ? Members
            : Members.Where(m => !string.IsNullOrEmpty(m.FullName) &&
                                 m.FullName.Contains(SearchedFullName, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        AlertService.OnAlert += HandleAlert;
        _cts = new CancellationTokenSource();
        await LoadMembersAsync(_cts.Token).ConfigureAwait(false);
        Reset(invokeStateChanged: true);
    }

    private void HandleAlert(string? message)
    {
        // Set message and visibility based on whether message is null/empty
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
            // Operation was cancelled - nothing to do
            Logger?.LogDebug("LoadMembersAsync cancelled.");
            Members = new List<MemberRead>();
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Failed to load members.");
            Members = new List<MemberRead>();
            try
            {
                AlertService?.ShowAlert("Unable to load members. Please try again later.");
                // Ensure UI shows the alert
                AlertMessage = "Unable to load members. Please try again later.";
                IsAlertVisible = true;
            }
            catch { /* swallow UI notification errors */ }
        }
        finally
        {
            // Ensure UI reflects loaded/empty state
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task Submit()
    {
        // Clear any previous alert state
        AlertMessage = string.Empty;
        IsAlertVisible = false;

        if (string.IsNullOrWhiteSpace(ContributionPurposeToAdd?.PurposeName))
        {
            AlertService?.ShowAlert("Purpose name is required.");
            AlertMessage = "Purpose name is required.";
            IsAlertVisible = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        try
        {
            // If FullName was not explicitly set, try to map from SearchedFullName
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
                //AlertMessage = "Failed to create campaign.";
                IsAlertVisible = true;
                AlertService?.ShowAlert(AlertMessage);
                return;
            }

            // Set success message and show alert
            AlertMessage = $"{ContributionPurposeToAdd.PurposeName} has been added successfully.";
            IsAlertVisible = true;
            AlertService?.ShowAlert(AlertMessage);

            Reset(invokeStateChanged: false);

            // Navigate after successful operation on the UI thread
            await InvokeAsync(() => Navigation.NavigateTo("/contributionreport"));
        }
        catch (InvalidOperationException ex)
        {
            // Business logic from backend surfaced as an InvalidOperationException
            AlertMessage = ex.Message;
            IsAlertVisible = true;
            AlertService?.ShowAlert(AlertMessage);
        }
        catch (ArgumentException ex)
        {
            // Validation errors from repository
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
            catch { /* swallow */ }
        }
        finally
        {
            IsSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task GoBackToHome()
    {
        await JSRuntime.InvokeVoidAsync("history.back");
    }

    protected async Task NavigateToHome()
    {
        if (JSRuntime is not null)
        {
            try
            {
                await JSRuntime.InvokeVoidAsync("history.back");
            }
            catch (Exception ex)
            {
                Logger?.LogDebug(ex, "JS history.back failed, falling back to NavigationManager.");
                Navigation.NavigateTo("/");
            }
        }
        else
        {
            Navigation.NavigateTo("/");
        }
    }

    private void Reset(bool invokeStateChanged = true)
    {
        ContributionPurposeToAdd = new ContributionPurposeToAddDto();
        IsSubmitting = false;
        SearchedFullName = string.Empty;
        IsAlertVisible = false; // hide alert when resetting the form
        // Only notify UI when caller asks for it
        if (invokeStateChanged)
            StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            AlertService.OnAlert -= HandleAlert;
            _cts?.Cancel();
        }
        catch { /* ignore */ }

        _cts?.Dispose();
        await Task.CompletedTask;
    }
}
