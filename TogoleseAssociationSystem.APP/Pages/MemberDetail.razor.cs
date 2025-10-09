using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MemberDetailComponent : ComponentBase, IDisposable
{
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;

    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public Guid Id { get; set; }
    [Parameter] public bool IsAlertVisible { get; set; }
    [Parameter] public bool IsVisible { get; set; }

    public MemberRead? Member { get; set; }

    protected decimal TotalCount { get; private set; } = 0;
    protected bool isSubmitting = false;

    private readonly object _loadLock = new();
    private CancellationTokenSource? _cts;
    private bool _hasLoaded = false;
    private bool _isLoading = false;
    private Guid _currentLoadedId = Guid.Empty;
    private bool _disposed = false;

    protected override void OnInitialized()
    {
        // Subscribe to alerts and location changes.
        AlertService.OnAlert += HandleAlert;
        Navigation.LocationChanged += OnLocationChanged;
        InitializeCts();
    }

    private void InitializeCts()
    {
        _cts?.Cancel();
        _cts?.Dispose();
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
            await SafeLoadMemberAsync(_cts?.Token ?? CancellationToken.None);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_hasLoaded)
        {
            _hasLoaded = true;
            await SafeLoadMemberAsync(_cts?.Token ?? CancellationToken.None);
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
                    .ToList() ?? new List<MembershipContributionReadDto?>();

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
            // Log if you have logger; show friendly alert
            AlertMessage = $"Failed to load member: {ex.Message}";
            AlertService.ShowAlert(AlertMessage);
            await InvokeAsync(StateHasChanged);
        }
    }

    // LocationChanged must be sync; use InvokeAsync to call the async loader.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // Cancel any inflight loads and create a fresh token
        InitializeCts();

        // Kick off load on UI synchronization context safely
        _ = InvokeAsync(async () =>
        {
            await SafeLoadMemberAsync(_cts?.Token ?? CancellationToken.None);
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
                // Optionally show a validation alert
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
            InitializeCts();
            await SafeLoadMemberAsync(_cts?.Token ?? CancellationToken.None);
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
        // This uses reflection defensively to avoid compile errors if Amount doesn't exist in the DTO signature.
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

        try
        {
            AlertService.OnAlert -= HandleAlert;
            Navigation.LocationChanged -= OnLocationChanged;
        }
        catch
        {
            // ignore unsubscribe failures
        }

        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
        catch
        {
            // ignore
        }

        GC.SuppressFinalize(this);
    }
}
