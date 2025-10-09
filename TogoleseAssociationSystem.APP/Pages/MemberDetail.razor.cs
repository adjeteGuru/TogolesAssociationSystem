using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MemberDetailComponent : ComponentBase, IDisposable
{
    /*
    Plan (pseudocode / detailed steps)
    1. Keep injected services and parameters as before.
    2. Initialize a non-null CancellationTokenSource (_cts) at construction to avoid null checks.
    3. Encapsulate event subscription/unsubscription into SubscribeEvents() and UnsubscribeEvents() helpers.
    4. Consolidate CTS initialization logic in ResetCts() which cancels/disposes and creates a fresh CTS.
    5. Ensure OnInitializedAsync:
       - Validate authentication and resolve member id by name.
       - If unauthorized, call NavigateToAccessDenied which will unregister events and navigate away.
       - If authorized, set IsAdmin and subscribe to AdminState/AlertService/Navigation events.
    6. Keep load logic but:
       - Use a non-null _cts.Token for cancellation.
       - Maintain single-load mutex with _loadLock and _isLoading flag.
       - Factor out initialization methods (InitializeMember).
    7. Use SafeLoadMemberAsync to prevent overlapping loads and swallow OperationCanceledException.
    8. When location changes, ResetCts and schedule a UI-synchronized SafeLoadMemberAsync task.
    9. Ensure Dispose unsubscribes all events and cancels/ disposes CTS.
    10. Small defensive improvements: use nameof in subscriptions, robust null checks and consistent state updates via InvokeAsync(StateHasChanged).
    */

    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;

    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public Guid Id { get; set; }
    [Parameter] public bool IsAlertVisible { get; set; }
    [Parameter] public bool IsVisible { get; set; }
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = null!;

    [Inject]
    public AdminState AdminState { get; set; } = default!;

    public MemberRead? Member { get; set; }

    protected decimal TotalCount { get; private set; } = 0;
    protected bool isSubmitting = false;

    private readonly object _loadLock = new();
    private CancellationTokenSource _cts = new();
    private bool _hasLoaded = false;
    private bool _isLoading = false;
    private Guid _currentLoadedId = Guid.Empty;
    private bool _disposed = false;
    private bool _subscribedToEvents = false;
    protected bool IsAdmin { get; private set; } = false;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                NavigateToAccessDenied();
                return;
            }

            // Resolve name claims
            string? firstName = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "given_name", StringComparison.OrdinalIgnoreCase))?.Value;
            string? lastName = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "family_name", StringComparison.OrdinalIgnoreCase))?.Value;

            // Prefer values from existing Member if present (keeps previous behavior)
            firstName = Member?.FirstName ?? firstName;
            lastName = Member?.LastName ?? lastName;

            Guid? memberId = null;
            if (!string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName))
            {
                memberId = await MemberService.CheckExistingMemberByNameAsync(firstName, lastName);
            }

            if (!memberId.HasValue)
            {
                NavigateToAccessDenied();
                return;
            }

            var resolvedMember = await MemberService.GetMemberByIdAsync(memberId.Value) ?? new MemberRead();

            // successful resolution: set member and admin state, subscribe to events
            IsAdmin = resolvedMember.IsAdmin;
            AdminState.SetIsAdmin(IsAdmin);

            SubscribeEvents();

            ResetCts();

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // Cancellation requested: nothing to do
        }
        catch (Exception ex)
        {
            IsAdmin = false;
            try { AlertService.ShowAlert(ex.Message); } catch { /* ignore alert errors */ }
        }
    }

    private void SubscribeEvents()
    {
        if (_subscribedToEvents) return;

        AdminState.OnChange += HandleAdminStateChanged;
        AlertService.OnAlert += HandleAlert;
        Navigation.LocationChanged += OnLocationChanged;
        _subscribedToEvents = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_subscribedToEvents) return;

        try { AdminState.OnChange -= HandleAdminStateChanged; } catch { }
        try { AlertService.OnAlert -= HandleAlert; } catch { }
        try { Navigation.LocationChanged -= OnLocationChanged; } catch { }

        _subscribedToEvents = false;
    }

    private void HandleAdminStateChanged()
    {
        // Ensure we update UI on the synchronization context
        InvokeAsync(() =>
        {
            IsAdmin = AdminState.IsAdmin;
            StateHasChanged();
        });
    }

    private void NavigateToAccessDenied()
    {
        // perform cleanup before navigating away to avoid memory leaks or dangling operations
        try { _cts.Cancel(); } catch { /* ignore */ }

        UnsubscribeEvents();

        Navigation.NavigateTo("/accessdenied", replace: true);
    }

    private void ResetCts()
    {
        try
        {
            _cts.Cancel();
        }
        catch { /* ignore */ }

        try
        {
            _cts.Dispose();
        }
        catch { /* ignore */ }

        _cts = new CancellationTokenSource();
    }

    private void InitializeMember()
    {
        Member = new MemberRead();
    }

    protected override async Task OnParametersSetAsync()
    {
        // Only reload when Id changes (prevents duplicate work)
        if (_currentLoadedId != Id)
        {
            await SafeLoadMemberAsync(_cts.Token);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_hasLoaded)
        {
            _hasLoaded = true;
            await SafeLoadMemberAsync(_cts.Token);
        }
    }

    // Safe wrapper to ensure only one load runs at a time and respects cancellation.
    private async Task SafeLoadMemberAsync(CancellationToken cancellationToken)
    {
        // prevent overlapping loads
        lock (_loadLock)
        {
            if (_isLoading) return;
            _isLoading = true;
        }

        try
        {
            await LoadMemberAsync(cancellationToken);
        }
        finally
        {
            lock (_loadLock) { _isLoading = false; }
        }
    }

    private async Task LoadMemberAsync(CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested) return;

        try
        {
            InitializeMember();

            var member = await MemberService.GetMemberByIdAsync(Id);
            if (cancellationToken.IsCancellationRequested) return;

            if (member is not null)
            {
                Member = member;

                // Defensive filtering: memberships might be null and Amount may be nullable
                Member.Memberships = Member.Memberships?
                    .Where(x => x != null && (GetAmountSafely(x) != 0m))
                    .ToList() ?? [];

                CalculateTotalContributionByMember();
                _currentLoadedId = Id;
            }
            else
            {
                // Preserve existing AlertMessage logic but update safely
                AlertMessage = DisplayAlert();
            }

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // expected when cancellation occurs; swallow
        }
        catch (Exception ex)
        {
            AlertMessage = $"Failed to load member: {ex.Message}";
            try { AlertService.ShowAlert(AlertMessage); } catch { /* ignore alert errors */ }
            await InvokeAsync(StateHasChanged);
        }
    }

    // LocationChanged must be sync; use InvokeAsync to call the async loader.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // Cancel any inflight loads and create a fresh token
        ResetCts();

        // Kick off load on UI synchronization context safely
        _ = InvokeAsync(async () =>
        {
            await SafeLoadMemberAsync(_cts.Token);
        });
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void NavigateToAddContribution(Guid selectedMemberId)
    {
        Navigation.NavigateTo($"/membershipcreate/{selectedMemberId}/edit");
    }

    protected void NavigateToAddClaim(Guid selectedMemberId)
    {
        Navigation.NavigateTo($"/claimcreate/{selectedMemberId}/edit");
    }

    protected async Task UpdateMemberDetails(MemberRead member)
    {
        if (member is null) return;

        isSubmitting = true;

        try
        {
            if (string.IsNullOrWhiteSpace(member.Title)
                || string.IsNullOrWhiteSpace(member.NextOfKin)
                || string.IsNullOrWhiteSpace(member.Telephone)
                || string.IsNullOrWhiteSpace(member.FirstName)
                || string.IsNullOrWhiteSpace(member.LastName)
                || string.IsNullOrWhiteSpace(member.Email))
            {
                AlertService.ShowAlert("Please fill in all required fields.");
                return;
            }

            var memberUpdateDto = new MemberUpdateDto
            {
                Id = member.Id,
                FirstName = member.FirstName,
                LastName = member.LastName,
                Title = member.Title,
                Telephone = member.Telephone,
                Address = member.Address,
                Postcode = member.Postcode,
                Email = member.Email,
                City = member.City,
                IsActive = member.IsActive,
                NextOfKin = member.NextOfKin,
                NextOfKinContact = member.NextOfKinContact,
                Relationship = member.Relationship
            };

            await MemberService.UpdateMemberDetails(memberUpdateDto);

            SetAlert($"{member.FirstName} {member.LastName} is updated successfully");

            // Reload fresh data after update
            ResetCts();
            await SafeLoadMemberAsync(_cts.Token);
        }
        catch (Exception ex)
        {
            AlertService.ShowAlert($"Failed to update member: {ex.Message}");
        }
        finally
        {
            isSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    public void SetAlert(string message)
    {
        AlertService.ShowAlert(message);
    }

    private void HandleAlert(string message)
    {
        IsAlertVisible = true;
        AlertMessage = message;
        _ = InvokeAsync(StateHasChanged);
    }

    private string DisplayAlert()
    {
        if (string.IsNullOrEmpty(AlertMessage)) return string.Empty;

        if (AlertMessage.Contains("401 Unauthorized.", StringComparison.OrdinalIgnoreCase))
        {
            return $"{AlertMessage}{AlertType.Warning}";
        }
        else if (AlertMessage.Contains("403 Forbidden.", StringComparison.OrdinalIgnoreCase))
        {
            return $"{AlertMessage}{AlertType.Danger}";
        }
        return $"success {AlertType.Success}";
    }

    private void CalculateTotalContributionByMember()
    {
        // Defensive: memberships or amount may be null
        TotalCount = Member?.Memberships?.Sum(m => GetAmountSafely(m)) ?? 0m;
    }

    private decimal GetAmountSafely(MembershipContributionReadDto? dto)
    {
        if (dto is null) return 0m;

        // Try to access Amount property if present; otherwise default to 0
        var prop = dto.GetType().GetProperty("Amount");
        if (prop is null) return 0m;
        var val = prop.GetValue(dto);
        if (val is decimal dec) return dec;
        if (val is double d) return Convert.ToDecimal(d);
        if (val is float f) return Convert.ToDecimal(f);
        if (val is int i) return i;
        if (val is long l) return l;
        return 0m;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        UnsubscribeEvents();

        try
        {
            _cts.Cancel();
        }
        catch { /* ignore */ }

        try
        {
            _cts.Dispose();
        }
        catch { /* ignore */ }

        GC.SuppressFinalize(this);
    }
}
