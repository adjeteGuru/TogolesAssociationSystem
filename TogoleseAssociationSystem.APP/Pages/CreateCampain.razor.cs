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

    protected bool IsSubmitting { get; private set; } = false;

    protected IEnumerable<MemberRead> FilteredMembers =>
        string.IsNullOrWhiteSpace(SearchedFullName)
            ? Members
            : Members.Where(m => !string.IsNullOrEmpty(m.FullName) &&
                                 m.FullName.Contains(SearchedFullName, StringComparison.OrdinalIgnoreCase));

    protected override async Task OnInitializedAsync()
    {
        _cts = new CancellationTokenSource();
        await LoadMembersAsync(_cts.Token).ConfigureAwait(false);
        Reset(invokeStateChanged: true);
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
        if (IsSubmitting)
            return;

        if (string.IsNullOrWhiteSpace(ContributionPurposeToAdd?.PurposeName))
        {
            AlertService?.ShowAlert("Purpose name is required.");
            return;
        }

        IsSubmitting = true;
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

            await CampaignService.CreateAsync(ContributionPurposeToAdd).ConfigureAwait(false);

            AlertMessage = $"{ContributionPurposeToAdd.PurposeName} has been added successfully.";
            try
            {
                AlertService?.ShowAlert(AlertMessage);
            }
            catch (Exception ex)
            {
                Logger?.LogWarning(ex, "Alert service failed to show success message.");
            }

            Reset(invokeStateChanged: false);

            // Navigate after successful operation on the UI thread
            await InvokeAsync(() => Navigation.NavigateTo("/contributionreport"));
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
                AlertService?.ShowAlert("Unable to add campaign. Please try again.");
            }
            catch { /* swallow */ }
        }
        finally
        {
            IsSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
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
        // Only notify UI when caller asks for it
        if (invokeStateChanged)
            StateHasChanged();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            _cts?.Cancel();
        }
        catch { /* ignore */ }

        _cts?.Dispose();
        await Task.CompletedTask;
    }
}
