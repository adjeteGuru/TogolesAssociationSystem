using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class MemberDetailComponent : ComponentBase, IDisposable
{
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IMembershipService MembershipService { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public Guid Id { get; set; }
    [Parameter] public bool IsAlertVisible { get; set; }
    public MemberRead? Member { get; set; }
    protected decimal TotalCount { get; private set; } = 0;
    protected bool isSubmitting = false;

    // Pagination properties
    protected int currentPage = 1;
    protected int pageSize = 20;
    protected int totalPages = 1;
    protected int totalContributions = 0;
    protected bool isLoadingPage = false;

    private readonly object _loadLock = new();
    private readonly object _ctsLock = new();
    private CancellationTokenSource _cts = new();
    private bool _hasLoaded = false;
    private bool _isLoading = false;
    private Guid _currentLoadedId = Guid.Empty;
    private bool _disposed = false;
    private bool _subscribedToEvents = false;
    private Guid loggedMemberId;

    // Prevent re-entrant navigation/loads and throttling loops
    private string _lastNavigationUri = string.Empty;
    private DateTime? _lastLoadFailedAt;
    private readonly TimeSpan _loadFailureCooldown = TimeSpan.FromSeconds(5);

    protected override async Task OnInitializedAsync()
    {
        // Reset alert state on initialization
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        var memberIdClaim = user.Claims.FirstOrDefault(c => c.Type == "member_id" || c.Type == "id" || c.Type == "sub")?.Value;
        if (!string.IsNullOrEmpty(memberIdClaim) && Guid.TryParse(memberIdClaim, out var memberId))
        {
            loggedMemberId = memberId;
        }
        try
        {
            await MembershipService.CleanupUnpaidMembershipsAsync(loggedMemberId);

            SubscribeEvents();
            ResetCts();
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // cancellation expected: no-op
        }
        catch (Exception ex)
        {
            try { AlertService.ShowAlert(ex.Message); } catch { }
        }
    }

    private void SubscribeEvents()
    {
        if (_subscribedToEvents) return;

        AlertService.OnAlert += HandleAlert;
        Navigation.LocationChanged += OnLocationChanged;
        _subscribedToEvents = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_subscribedToEvents) return;

        try { AlertService.OnAlert -= HandleAlert; } catch { }
        try { Navigation.LocationChanged -= OnLocationChanged; } catch { }

        _subscribedToEvents = false;
    }

    private void ResetCts()
    {
        lock (_ctsLock)
        {
            try { _cts.Cancel(); } catch { }
            try { _cts.Dispose(); } catch { }
            _cts = new CancellationTokenSource();
        }
    }

    private CancellationToken GetTokenSafely()
    {
        lock (_ctsLock)
        {
            try
            {
                return _cts.Token;
            }
            catch (ObjectDisposedException)
            {
                _cts = new CancellationTokenSource();
                return _cts.Token;
            }
        }
    }

    private void InitializeMember()
    {
        Member = new MemberRead();
    }

    protected override async Task OnParametersSetAsync()
    {
        // Reset alert state when parameters change
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            // Redirect to login if the user is not authenticated
            Navigation.NavigateTo("/login");
            return;
        }

        var memberIdClaim = user.Claims.FirstOrDefault(c => c.Type == "member_id" || c.Type == "id" || c.Type == "sub")?.Value;
        if (!string.IsNullOrEmpty(memberIdClaim) && Guid.TryParse(memberIdClaim, out var memberId))
        {
            loggedMemberId = memberId;
        }
        // Resolve the current member ID if not provided
        if (Id == Guid.Empty)
        {
            //Id = await ResolveCurrentMemberIdAsync();
            (var isCompletede, MemberRead loggedMember) = await IsMemberRegistrationComplete(loggedMemberId);

            Id = loggedMember.Id;
            if (Id == Guid.Empty)
            {
                // No ID resolved, navigate to the home page
                Navigation.NavigateTo("/");
                return;
            }
        }

        // Check if the user's registration is complete
        (var isCompleted, MemberRead memberRead) = await IsMemberRegistrationComplete(Id);

        if (!isCompleted && !Navigation.Uri.Contains("/createmember", StringComparison.OrdinalIgnoreCase))
        {
            // Redirect to CreateMember page if registration is incomplete
            Navigation.NavigateTo("/createmember");
            return;
        }

        // Load the member details
        if (_currentLoadedId != Id || Member == null)
        {
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    private async Task<(bool, MemberRead)> IsMemberRegistrationComplete(Guid? memberId)
    {
        var (isComplete, memberRead) = await MemberService.IsMemberRegistrationComplete(memberId);
        return (isComplete, memberRead);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !_hasLoaded)
        {
            _hasLoaded = true;
            await SafeLoadMemberAsync(GetTokenSafely());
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

        // If recent load failed, avoid immediate retry to prevent tight loop
        if (_lastLoadFailedAt.HasValue && DateTime.UtcNow - _lastLoadFailedAt.Value < _loadFailureCooldown)
        {
            return;
        }

        try
        {
            InitializeMember();

            try
            {
                isLoadingPage = true;
                var member = await MemberService.GetMemberByIdAsync(Id, currentPage, pageSize); // service will return null for 404
                if (member is null)
                {
                    AlertService.ShowAlert($"Member with id {Id} not found (404). Redirecting...");
                    if (!Navigation.Uri.EndsWith("/notfound", StringComparison.OrdinalIgnoreCase))
                    {
                        Navigation.NavigateTo("/notfound");
                    }
                    return;
                }

                Member = member;

                // Extract pagination info
                totalContributions = member.TotalContributionsCount;
                totalPages = member.TotalPages;
                currentPage = member.CurrentPage;

                // The API now returns filtered memberships (excluding zero amounts) and calculated total
                // No need for client-side filtering or calculation anymore!
                TotalCount = member.TotalContributions;

                _currentLoadedId = Id;
                _lastLoadFailedAt = null;
            }
            catch (HttpRequestException hx)
            {
                _lastLoadFailedAt = DateTime.UtcNow;
                AlertService.ShowAlert($"Server error while loading member: {hx.Message}");
            }
            catch (Exception ex)
            {
                _lastLoadFailedAt = DateTime.UtcNow;
                AlertService.ShowAlert($"Failed to load member: {ex.Message}");
            }
            finally
            {
                isLoadingPage = false;
            }

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // expected when cancellation occurs; swallow
            isLoadingPage = false;
        }
        catch (Exception ex)
        {
            _lastLoadFailedAt = DateTime.UtcNow;
            AlertMessage = $"Failed to load member: {ex.Message}";
            isLoadingPage = false;
            try { AlertService.ShowAlert(AlertMessage); } catch { /* ignore alert errors */ }
            await InvokeAsync(StateHasChanged);
        }
    }

    // LocationChanged must be sync; use InvokeAsync to call the async loader.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // Cancel any inflight loads and create a fresh token
        ResetCts();

        // If navigation did not actually change, ignore to avoid loops
        var currentUri = Navigation.Uri;
        if (string.Equals(_lastNavigationUri, currentUri, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }
        _lastNavigationUri = currentUri;

        _ = InvokeAsync(async () =>
        {
            await SafeLoadMemberAsync(GetTokenSafely());
        });
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void NavigateToAddContribution(Guid selectedMemberId)
    {
        var target = $"/membershipcreate/{selectedMemberId}/edit";
        if (!Navigation.Uri.EndsWith(target, StringComparison.OrdinalIgnoreCase))
            Navigation.NavigateTo(target);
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
            await SafeLoadMemberAsync(GetTokenSafely());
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

    // Accept nullable message to match Action<string?> delegate in IAlertService
    private void HandleAlert(string? message)
    {
        IsAlertVisible = true;
        AlertMessage = message ?? string.Empty;
        _ = InvokeAsync(StateHasChanged);
    }

    private void CalculateTotalContributionByMember()
    {
        // Defensive: memberships or amount may be null
        TotalCount = Member?.Memberships?.Sum(m => GetAmountSafely(m)) ?? 0m;
    }

    private static decimal GetAmountSafely(ContributionReadDto? dto)
    {
        if (dto is null) return 0m;

        // Try to access Amount property if present; otherwise default to 0
        var prop = dto.GetType().GetProperty("Amount");
        if (prop is null) return 0m;
        var val = prop.GetValue(dto);
        if (val is decimal dec) return dec;
        if (val is double d) return Convert.ToDecimal(d);
        if (val is long l) return l;
        if (val is int i) return i;
        return 0m;
    }

    protected string GetInitials(string? firstName, string? lastName)
    {
        var firstInitial = !string.IsNullOrEmpty(firstName) ? firstName[0].ToString().ToUpper() : "";
        var lastInitial = !string.IsNullOrEmpty(lastName) ? lastName[0].ToString().ToUpper() : "";
        return firstInitial + lastInitial;
    }

    //protected async Task CleanupUnpaidMemberships()
    //{
    //    try
    //    {
    //        var removedCount = await MembershipService.CleanupUnpaidMembershipsAsync(loggedMemberId);
    //        AlertService.ShowAlert($"{removedCount} unpaid membership(s) removed successfully.");

    //        // Reload member data to reflect changes
    //        ResetCts();
    //        await SafeLoadMemberAsync(GetTokenSafely());
    //    }
    //    catch (Exception ex)
    //    {
    //        AlertService.ShowAlert($"Failed to cleanup unpaid memberships: {ex.Message}");
    //    }
    //}

    // Pagination methods
    protected async Task NextPage()
    {
        if (currentPage < totalPages)
        {
            currentPage++;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task PreviousPage()
    {
        if (currentPage > 1)
        {
            currentPage--;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task GoToPage(int page)
    {
        if (page >= 1 && page <= totalPages && page != currentPage)
        {
            currentPage = page;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task ChangePageSize(int newPageSize)
    {
        if (newPageSize != pageSize && newPageSize > 0)
        {
            pageSize = newPageSize;
            currentPage = 1; // Reset to first page when changing page size
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task HandlePageSizeChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var newSize))
        {
            await ChangePageSize(newSize);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        UnsubscribeEvents();

        try { lock (_ctsLock) { _cts.Cancel(); } } catch { /* ignore */ }

        try { lock (_ctsLock) { _cts.Dispose(); } } catch { /* ignore */ }

        GC.SuppressFinalize(this);
    }
}
