using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using System.Security.Claims;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

[Authorize(Policy = "AdminPrivilege")]
public class MemberListComponent : ComponentBase, IDisposable
{
    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Inject]
    public ILogger<MemberListComponent> Logger { get; set; } = default!;

    [Parameter]
    public bool DisplayAlert { get; set; }

    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    public List<MemberRead> Members { get; set; } = new List<MemberRead>();

    public MemberRead Member { get; set; } = new MemberRead();

    public string? ErrorMessage { get; set; }

    [Parameter]
    public string? Message { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    protected int CurrentPage { get; set; } = 1;

    protected int ItemsPerPage { get; set; } = 20;
    protected int TotalCount { get; set; } = 0;
    protected int TotalPages { get; set; } = 0;
    // Search filter
    protected string searchLastName = string.Empty;

    protected bool IsAdmin { get; private set; } = false;

    private CancellationTokenSource _cts = new();
    private bool _hasMorePages = true;
    private bool _subscribedToEvents = false;

    protected override async Task OnInitializedAsync()
    {
        // Reset alert state on initialization
        DisplayAlert = false;
        AlertMessage = string.Empty;

        Members = [];
        _cts = new CancellationTokenSource();

        try
        {
            AuthenticationState authState = await AuthenticationState.GetAuthenticationStateAsync();
            ClaimsPrincipal user = authState.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                Navigation.NavigateTo("/login", true);
                return;
            }

            // First check the isAdmin claim (fast, prevents extra service calls for non-admins)
            bool isAdminFromClaim = false;
            string? isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out bool parsedFlag))
            {
                isAdminFromClaim = parsedFlag;
            }
            else if (user.IsInRole("Admin") || user.Claims.Any(c => string.Equals(c.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase) && c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                isAdminFromClaim = true;
            }

            if (!isAdminFromClaim)
            {
                // Deny early if the JWT claims do not indicate admin
                NavigateToAccessDenied();
                return;
            }

            // resolve name (prefer "name", fallback to given_name/family_name)
            string? nameClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "name", StringComparison.OrdinalIgnoreCase))?.Value;
            string? firstName = null;
            string? lastName = null;
            string? email = null;

            if (!string.IsNullOrWhiteSpace(nameClaim))
            {
                string[] parts = nameClaim.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0) firstName = parts[0];
                if (parts.Length > 1) lastName = string.Join(' ', parts.Skip(1));
            }
            else
            {
                firstName = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "given_name", StringComparison.OrdinalIgnoreCase))?.Value;
                lastName = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "family_name", StringComparison.OrdinalIgnoreCase))?.Value;
                email = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "email", StringComparison.OrdinalIgnoreCase))?.Value;
            }

            // prefer values from Member if present (keeps previous behavior)
            firstName = Member?.FirstName ?? firstName;
            lastName = Member?.LastName ?? lastName;

            Guid? memberId = null;
            if (!string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName))
            {
                memberId = await MemberService.CheckExistingMemberByNameAsync(firstName, lastName, email);
            }

            if (!memberId.HasValue)
            {
                Navigation.NavigateTo("/login", true);
            }

            MemberRead? resolvedMember = await MemberService.GetMemberByIdAsync(memberId.Value);

            if (resolvedMember == null)
            {
                NavigateToAccessDenied();
                return;
            }

            // successful resolution: set member and admin state, subscribe to events
            Member = resolvedMember;
            IsAdmin = true; // we already verified via claim/role; set flag directly
            //AdminState.SetIsAdmin(IsAdmin);
            //AdminState.OnChange += HandleAdminStateChanged;
            AlertService.OnAlert += HandleAlert;
            _subscribedToEvents = true;

            // load first page
            await LoadMembers(_cts.Token).ConfigureAwait(false);
            // ensure UI updates on main sync context
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // Cancellation requested: nothing to do
        }
        catch (Exception ex)
        {
            IsAdmin = false;

            Logger.LogError(
                ex,
                "Failed to initialize MemberListComponent");

            try
            {
                AlertService.ShowAlert(ex.Message);
            }
            catch
            {
                // ignore alert failures
            }
        }
    }

    protected void OnSearchChanged(ChangeEventArgs e)
    {
        searchLastName = e.Value?.ToString() ?? string.Empty;
        StateHasChanged();
    }

    protected void OnSearchInput(ChangeEventArgs e)
    {
        searchLastName = e.Value?.ToString() ?? string.Empty;
    }

    protected async Task OnSearchKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Enter")
        {
            await HandleSearch(searchLastName);
        }
    }

    protected void ClearSearch()
    {
        searchLastName = string.Empty;
        _ = HandleSearch(string.Empty); // Reload all members
    }

    protected List<MemberRead> GetPagedMembers()
    {
        // We are using server-side paging: Members contains the current page items.
        if (Members == null || Members.Count == 0)
        {
            return [];
        }
        return [.. Members];
    }

    protected bool CanGoToPreviousPage() => CurrentPage > 1;

    protected bool CanGoToNextPage() => _hasMorePages;

    protected async Task GoToPreviousPage()
    {
        if (!CanGoToPreviousPage()) return;

        CurrentPage--;
        await LoadMembersWithFilter(_cts.Token);
    }

    protected async Task GoToNextPage()
    {
        if (!CanGoToNextPage()) return;

        CurrentPage++;
        await LoadMembersWithFilter(_cts.Token);
    }

    private async Task LoadMembersWithFilter(CancellationToken cancellationToken)
    {
        // Use the current search filter when loading members
        string? filter = string.IsNullOrWhiteSpace(searchLastName) ? null : searchLastName;

        try
        {
            IEnumerable<MemberRead> membersEnumerable = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, filter);
            List<MemberRead> membersList = (membersEnumerable ?? Enumerable.Empty<MemberRead>()).ToList();

            // update TotalCount from service-provided header
            TotalCount = MemberService.LastTotalCount;

            // compute page info and hasMorePages based on total count
            TotalPages = ItemsPerPage > 0 ? (int)Math.Ceiling((decimal)TotalCount / ItemsPerPage) : 0;
            _hasMorePages = CurrentPage < TotalPages;

            Members = membersList;
            ErrorMessage = null;

            // update UI
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // ignore cancellations
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task LoadMembers(CancellationToken cancellationToken)
    {
        try
        {
            // clear current members and load the page from service
            IEnumerable<MemberRead> membersEnumerable = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, null);
            List<MemberRead> membersList = (membersEnumerable ?? Enumerable.Empty<MemberRead>()).ToList();

            // update TotalCount from service-provided header
            TotalCount = MemberService.LastTotalCount;

            // compute page info and hasMorePages based on total count
            TotalPages = ItemsPerPage > 0 ? (int)Math.Ceiling((decimal)TotalCount / ItemsPerPage) : 0;

            // determine if there are more pages: if returned count equals requested page size, there may be more
            //_hasMorePages = membersList.Count >= ItemsPerPage;
            _hasMorePages = CurrentPage < TotalPages;

            Members = membersList;
            ErrorMessage = null;

            // update UI
            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // ignore cancellations
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            await InvokeAsync(StateHasChanged);
        }
    }

    private void HandleAlert(string message)
    {
        // Event invoked from AlertService - update UI on Blazor sync context
        InvokeAsync(() =>
        {
            IsVisible = true;
            DisplayAlert = true;
            Message = message;
            StateHasChanged();
        });
    }

    public async Task HandleSearch(string filter)
    {
        try
        {
            // reset to first page for search
            CurrentPage = 1;
            IEnumerable<MemberRead> searchedMembers = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, filter);
            Members = (searchedMembers ?? Enumerable.Empty<MemberRead>()).ToList();

            // Update total count and pagination info from service
            TotalCount = MemberService.LastTotalCount;
            TotalPages = ItemsPerPage > 0 ? (int)Math.Ceiling((decimal)TotalCount / ItemsPerPage) : 0;
            _hasMorePages = CurrentPage < TotalPages;

            // Clear error message on successful search
            ErrorMessage = null;

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // ignore
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error searching members: {ex.Message}";
            await InvokeAsync(StateHasChanged);
        }
    }

    protected void NavigateToDetails(Guid id)
    {
        Navigation.NavigateTo($"/memberdetail/{id}/edit");
    }

    protected void NavigateToCreate()
    {
        Navigation.NavigateTo("/register");
    }

    protected string GetInitials(string? firstName, string? lastName)
    {
        string firstInitial = !string.IsNullOrEmpty(firstName) ? firstName[0].ToString().ToUpper() : "";
        string lastInitial = !string.IsNullOrEmpty(lastName) ? lastName[0].ToString().ToUpper() : "";
        return firstInitial + lastInitial;
    }

    protected string GetGenderClass(string? title)
    {
        if (string.IsNullOrEmpty(title)) return "bg-secondary bg-opacity-10 text-secondary";

        string lowerTitle = title.ToLower();
        if (lowerTitle == "mr" || lowerTitle == "dr")
            return "bg-primary bg-opacity-10 text-primary";
        else if (lowerTitle == "miss" || lowerTitle == "mrs" || lowerTitle == "ms")
            return "bg-danger bg-opacity-10 text-danger";

        return "bg-secondary bg-opacity-10 text-secondary";
    }

    protected string GetGenderBadgeClass(string? title)
    {
        if (string.IsNullOrEmpty(title)) return "";

        string lowerTitle = title.ToLower();
        if (lowerTitle == "mr" || lowerTitle == "dr")
            return "gender-male";
        else if (lowerTitle == "miss" || lowerTitle == "mrs" || lowerTitle == "ms")
            return "gender-female";

        return "";
    }

    protected string GetGenderIcon(string? title)
    {
        if (string.IsNullOrEmpty(title)) return "bi-person";

        string lowerTitle = title.ToLower();
        if (lowerTitle == "mr" || lowerTitle == "dr")
            return "bi-gender-male";
        else if (lowerTitle == "miss" || lowerTitle == "mrs" || lowerTitle == "ms")
            return "bi-gender-female";

        return "bi-person";
    }

    protected string GetGender(string? title)
    {
        if (string.IsNullOrEmpty(title)) return "Unknown";

        string lowerTitle = title.ToLower();
        if (lowerTitle == "mr" || lowerTitle == "dr")
            return "Male";
        else if (lowerTitle == "miss" || lowerTitle == "mrs" || lowerTitle == "ms")
            return "Female";

        return "Unknown";
    }

    private void NavigateToAccessDenied()
    {
        // perform cleanup before navigating away to avoid memory leaks or dangling operations
        try
        {
            _cts.Cancel();
        }
        catch { /* ignore */ }

        if (_subscribedToEvents)
        {
            //try { AdminState.OnChange -= HandleAdminStateChanged; } catch { }
            try { AlertService.OnAlert -= HandleAlert; } catch { }
            _subscribedToEvents = false;
        }

        Navigation.NavigateTo("/accessdenied", replace: true);
    }

    public void Dispose()
    {
        // unsubscribe and cancel pending operations to avoid memory leaks
        try
        {
            _cts.Cancel();
            _cts.Dispose();
        }
        catch { /* ignore */ }

        if (_subscribedToEvents)
        {
            //try { AdminState.OnChange -= HandleAdminStateChanged; } catch { }
            try { AlertService.OnAlert -= HandleAlert; } catch { }
            _subscribedToEvents = false;
        }

        GC.SuppressFinalize(this);
    }
}
