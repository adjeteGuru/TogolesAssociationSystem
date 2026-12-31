using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Net;
using System.Security.Claims;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class MemberDetailComponent : ComponentBase, IDisposable
{
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] public ILogger<MemberDetailComponent> Logger { get; set; } = null!;
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public Guid Id { get; set; }
    [Parameter] public bool IsAlertVisible { get; set; }
    public MemberRead? Member { get; set; }
    protected bool IsCurrentUserAdmin { get; private set; }
    protected bool IsOwnProfile => Member?.Id == loggedMemberId;
    protected bool IsSavingKinSharing { get; private set; }
    protected string? KinSharingMessage { get; private set; }
    protected bool KinSharingSaved { get; private set; }

    protected async Task ToggleKinSharingAsync()
    {
        if (Member is not { } member || !IsOwnProfile || IsSavingKinSharing) return;
        bool enabled = !member.SharesNextOfKinContact;
        IsSavingKinSharing = true;
        KinSharingMessage = null;
        KinSharingSaved = false;
        try
        {
            bool saved = await MemberService.SetNextOfKinSharingAsync(enabled);
            if (!ReferenceEquals(Member, member)) return;
            if (saved) member.SharesNextOfKinContact = enabled;
            KinSharingSaved = saved;
            KinSharingMessage = saved ? "Sharing preference saved." : "Sharing preference could not be saved. Try again.";
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            Logger.LogWarning(ex, "Saving next-of-kin contact sharing could not be confirmed.");
            if (ReferenceEquals(Member, member))
                KinSharingMessage = "The change could not be confirmed. Refresh your profile before trying again.";
        }
        finally
        {
            IsSavingKinSharing = false;
        }
    }
    protected bool IsConfirmingTemporaryPasswordReset { get; private set; }
    protected bool IsIssuingTemporaryPassword { get; private set; }
    protected string? IssuedTemporaryPassword { get; private set; }
    protected DateTime? TemporaryPasswordExpiresAt { get; private set; }
    protected string? ProfileLoadError { get; private set; }
    protected string? ProfileUpdateError { get; private set; }
    protected bool CanRetryProfileLoad => _retryPage.HasValue;
    protected decimal TotalCount { get; private set; } = 0;
    protected bool isSubmitting = false;

    // Pagination properties
    protected int currentPage = 1;
    protected int pageSize = 20;
    protected int totalPages = 1;
    protected int totalContributions = 0;
    protected bool isLoadingPage = false;

    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private readonly object _ctsLock = new();
    private CancellationTokenSource _cts = new();
    private int _parametersVersion;
    private Guid _currentLoadedId = Guid.Empty;
    private bool _disposed = false;
    private bool _subscribedToEvents = false;
    private Guid loggedMemberId;
    private (int Number, int Size)? _retryPage;

    protected override async Task OnInitializedAsync()
    {
        // Reset alert state on initialization
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        AuthenticationState authState = await AuthenticationState.GetAuthenticationStateAsync();

        if (authState.User.Identity?.IsAuthenticated != true)
        {
            Navigation.NavigateTo("/login", true);
            return;
        }

        ClaimsPrincipal user = authState.User;
        string? isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        IsCurrentUserAdmin = bool.TryParse(isAdminClaim, out bool isAdmin) && isAdmin;

        string? memberIdClaim = user.Claims.FirstOrDefault(c => c.Type == "member_id" || c.Type == "id" || c.Type == "sub")?.Value;

        if (!Guid.TryParse(memberIdClaim, out loggedMemberId))
        {
            Navigation.NavigateTo("/login", true);
            return;
        }
        try
        {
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
            Logger.LogWarning(ex, "Failed during member initialization. Redirecting to login.");

            Navigation.NavigateTo("/login", true);
        }
    }

    private void SubscribeEvents()
    {
        if (_subscribedToEvents) return;

        AlertService.OnAlert += HandleAlert;
        _subscribedToEvents = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_subscribedToEvents) return;

        try { AlertService.OnAlert -= HandleAlert; } catch { }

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

    protected override async Task OnParametersSetAsync()
    {
        int parametersVersion = ++_parametersVersion;
        Guid targetId = Id;
        ResetCts();
        CancellationToken cancellationToken = GetTokenSafely();
        IsAlertVisible = false;
        AlertMessage = string.Empty;
        ProfileLoadError = null;
        ProfileUpdateError = null;
        _retryPage = null;
        if (targetId == Guid.Empty || targetId != _currentLoadedId)
        {
            Member = null;
            _currentLoadedId = Guid.Empty;
            currentPage = 1;
            totalPages = 1;
            totalContributions = 0;
            TotalCount = 0;
            IsConfirmingTemporaryPasswordReset = false;
            IssuedTemporaryPassword = null;
            TemporaryPasswordExpiresAt = null;
        }

        AuthenticationState authState = await AuthenticationState.GetAuthenticationStateAsync();

        if (parametersVersion != _parametersVersion || _disposed) return;
        ClaimsPrincipal user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            Navigation.NavigateTo("/login", true);
            return;
        }

        string? memberIdClaim = user.Claims.FirstOrDefault(c =>
                c.Type == "member_id" ||
                c.Type == "id" ||
                c.Type == "sub")
            ?.Value;

        if (!Guid.TryParse(memberIdClaim, out loggedMemberId))
        {
            Navigation.NavigateTo("/login", true);
            return;
        }

        if (targetId == Guid.Empty)
        {
            targetId = loggedMemberId;
            Id = targetId;
        }

        if (_currentLoadedId != targetId || Member == null)
        {
            await SafeLoadMemberAsync(cancellationToken, targetId);
        }
    }

    protected async Task RetryProfileLoadAsync()
    {
        if (isLoadingPage || _retryPage is not { } page) return;

        (currentPage, pageSize) = page;
        _retryPage = null;
        ResetCts();
        await SafeLoadMemberAsync(GetTokenSafely());
    }

    // Safe wrapper to ensure only one load runs at a time and respects cancellation.
    private async Task SafeLoadMemberAsync(CancellationToken cancellationToken, Guid? targetId = null)
    {
        Guid memberId = targetId ?? Id;
        try
        {
            await _loadLock.WaitAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { return; }

        try
        {
            await LoadMemberAsync(cancellationToken, memberId);
        }
        finally
        {
            _loadLock.Release();
        }
    }

    private async Task LoadMemberAsync(CancellationToken cancellationToken, Guid memberId)
    {
        if (cancellationToken.IsCancellationRequested || _disposed) return;

        isLoadingPage = true;
        ProfileLoadError = null;
        _retryPage = null;
        try
        {
            var (member, status) = await MemberService.GetMemberProfileAsync(memberId, currentPage, pageSize, cancellationToken);
            if (cancellationToken.IsCancellationRequested || _disposed) return;
            if (member is null)
            {
                ShowProfileLoadError(status);
                return;
            }

            if (!member.IsRegistrationComplete() && !Navigation.Uri.Contains("/createmember", StringComparison.OrdinalIgnoreCase))
            {
                Navigation.NavigateTo("/createmember");
                return;
            }

            Member = member;
            totalContributions = member.TotalContributionsCount;
            totalPages = member.TotalPages;
            currentPage = member.CurrentPage;
            pageSize = member.PageSize > 0 ? member.PageSize : pageSize;
            TotalCount = member.TotalContributions;
            _currentLoadedId = memberId;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || _disposed)
        {
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException
            or InvalidDataException or Newtonsoft.Json.JsonException)
        {
            Logger.LogWarning(ex, "Failed to load member profile {MemberId}.", memberId);
            if (!cancellationToken.IsCancellationRequested && !_disposed)
                ShowProfileLoadError((ex as HttpRequestException)?.StatusCode);
        }
        finally
        {
            isLoadingPage = false;
        }
    }

    private void ShowProfileLoadError(HttpStatusCode? status)
    {
        ProfileLoadError = status switch
        {
            HttpStatusCode.Unauthorized => "Sign in again to view this member profile.",
            HttpStatusCode.Forbidden => "You do not have permission to view this member profile.",
            HttpStatusCode.NotFound => "This member profile was not found. Check the address or contact an administrator.",
            HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable => "The service is busy. Wait a moment, then try again.",
            HttpStatusCode.RequestTimeout or HttpStatusCode.GatewayTimeout => "The profile request timed out. Try again.",
            HttpStatusCode code when (int)code >= 500 => "The profile service is unavailable. Try again later.",
            _ => "The member profile could not be loaded. Check your connection and try again."
        };

        if (status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            Member = null;
            _currentLoadedId = Guid.Empty;
            return;
        }

        _retryPage = (currentPage, pageSize);
        if (Member is { } member)
        {
            currentPage = member.CurrentPage;
            pageSize = member.PageSize > 0 ? member.PageSize : pageSize;
        }
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void BeginTemporaryPasswordReset()
    {
        if (IsCurrentUserAdmin && Member is not null)
        {
            IsConfirmingTemporaryPasswordReset = true;
        }
    }

    protected void CancelTemporaryPasswordReset()
    {
        IsConfirmingTemporaryPasswordReset = false;
    }

    protected async Task IssueTemporaryPasswordResetAsync()
    {
        if (!IsCurrentUserAdmin || Member is null || IsIssuingTemporaryPassword) return;

        Guid memberId = Member.Id;
        int parametersVersion = _parametersVersion;
        IsConfirmingTemporaryPasswordReset = false;
        IsIssuingTemporaryPassword = true;
        IssuedTemporaryPassword = null;
        TemporaryPasswordExpiresAt = null;
        try
        {
            AdminTemporaryPasswordResetResponse? result = await MemberService.IssueTemporaryPasswordResetAsync(memberId);
            if (_disposed || parametersVersion != _parametersVersion) return;
            if (result is null)
            {
                AlertService.ShowAlert("The temporary password reset could not be confirmed. Check its status before trying again.");
                return;
            }

            IssuedTemporaryPassword = result.TemporaryPassword;
            TemporaryPasswordExpiresAt = result.ExpiresAt;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Temporary password reset could not be confirmed for member {MemberId}.", memberId);
            if (!_disposed && parametersVersion == _parametersVersion)
                AlertService.ShowAlert("The temporary password reset could not be confirmed. Contact support before trying again.");
        }
        finally
        {
            IsIssuingTemporaryPassword = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected void DismissTemporaryPassword()
    {
        IssuedTemporaryPassword = null;
        TemporaryPasswordExpiresAt = null;
    }

    protected void NavigateToAddContribution(Guid selectedMemberId)
    {
        string target = $"/membershipcreate/{selectedMemberId}/edit";
        if (!Navigation.Uri.EndsWith(target, StringComparison.OrdinalIgnoreCase))
            Navigation.NavigateTo(target);
    }

    protected async Task UpdateMemberDetails(MemberRead member)
    {
        if (member is null || isSubmitting || isLoadingPage || !ReferenceEquals(member, Member) || member.Id != Id) return;

        isSubmitting = true;
        int parametersVersion = _parametersVersion;
        ProfileUpdateError = null;
        IsAlertVisible = false;

        try
        {
            if (string.IsNullOrWhiteSpace(member.Title)
                || string.IsNullOrWhiteSpace(member.NextOfKin)
                || string.IsNullOrWhiteSpace(member.Telephone)
                || string.IsNullOrWhiteSpace(member.FirstName)
                || string.IsNullOrWhiteSpace(member.LastName)
                || string.IsNullOrWhiteSpace(member.Email))
            {
                ProfileUpdateError = "Please fill in all required fields.";
                return;
            }

            MemberUpdateDto memberUpdateDto = new MemberUpdateDto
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

            HttpStatusCode status = await MemberService.UpdateMemberDetails(memberUpdateDto);

            if (_disposed || parametersVersion != _parametersVersion) return;
            if ((int)status is < 200 or >= 300)
            {
                ProfileUpdateError = status switch
                {
                    HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => "The update was not saved. Check your details and try again.",
                    HttpStatusCode.Unauthorized => "The update was not saved. Sign in again before trying to save.",
                    HttpStatusCode.Forbidden => "You do not have permission to update this profile.",
                    HttpStatusCode.NotFound => "The update was not saved because this profile could not be found.",
                    HttpStatusCode.Conflict => "The update was not saved. Refresh the profile and review your changes before trying again.",
                    HttpStatusCode.TooManyRequests => "The update was not saved. Wait a moment before trying again.",
                    _ => "The update could not be confirmed. Refresh the profile and check it before trying again."
                };
                return;
            }
            SetAlert($"{member.FirstName} {member.LastName} is updated successfully");

            // Reload fresh data after update
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or Newtonsoft.Json.JsonException)
        {
            Logger.LogError(ex, "Member profile update could not be confirmed for {MemberId}.", member.Id);
            if (!_disposed && parametersVersion == _parametersVersion)
                ProfileUpdateError = "The update could not be confirmed. Refresh the profile and check it before trying again.";
        }
        finally
        {
            isSubmitting = false;
        }
    }

    public void SetAlert(string message)
    {
        AlertService.ShowAlert(message);
    }

    private void HandleAlert(string? message)
    {
        IsAlertVisible = true;
        AlertMessage = message ?? string.Empty;
        _ = InvokeAsync(StateHasChanged);
    }

    protected string GetInitials(string? firstName, string? lastName)
    {
        string firstInitial = !string.IsNullOrEmpty(firstName) ? firstName[0].ToString().ToUpper() : "";
        string lastInitial = !string.IsNullOrEmpty(lastName) ? lastName[0].ToString().ToUpper() : "";
        return firstInitial + lastInitial;
    }

    // Pagination methods
    protected async Task NextPage()
    {
        if (!isLoadingPage && currentPage < totalPages)
        {
            currentPage++;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task PreviousPage()
    {
        if (!isLoadingPage && currentPage > 1)
        {
            currentPage--;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task GoToPage(int page)
    {
        if (!isLoadingPage && page >= 1 && page <= totalPages && page != currentPage)
        {
            currentPage = page;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task ChangePageSize(int newPageSize)
    {
        if (!isLoadingPage && newPageSize != pageSize && newPageSize > 0)
        {
            pageSize = newPageSize;
            currentPage = 1;
            ResetCts();
            await SafeLoadMemberAsync(GetTokenSafely());
        }
    }

    protected async Task HandlePageSizeChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out int newSize))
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
