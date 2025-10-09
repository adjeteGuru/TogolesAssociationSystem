using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MemberListComponent : ComponentBase, IDisposable
{

    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public AdminState AdminState { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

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

    protected int ItemsPerPage { get; set; } = 10;

    protected int TotalCount { get; set; } = 100;

    protected bool IsAdmin { get; private set; } = false;

    protected List<MemberRead> GetPagedMembers()
    {
        if (Members == null || !Members.Any())
        {
            return new List<MemberRead>();
        }
        return Members.Skip((CurrentPage - 1) * ItemsPerPage).Take(ItemsPerPage).ToList();
    }

    protected override async Task OnInitializedAsync()
    {
        Members = new List<MemberRead>();
        try
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;

            // Require authenticated user and corresponding Member to be admin
            if (user.Identity?.IsAuthenticated == true)
            {
                var name = user.Claims.FirstOrDefault(c => c.Type == "name")?.Value;
                string? firstName = null;
                string? lastName = null;

                if (!string.IsNullOrWhiteSpace(name))
                {
                    var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 0) firstName = parts[0];
                    if (parts.Length > 1) lastName = string.Join(' ', parts.Skip(1));
                }

                firstName = Member?.FirstName ?? firstName;
                lastName = Member?.LastName ?? lastName;

                Guid? memberId = null;
                if (!string.IsNullOrWhiteSpace(firstName) || !string.IsNullOrWhiteSpace(lastName))
                {
                    memberId = await MemberService.CheckExistingMemberByNameAsync(firstName, lastName);
                }

                if (!memberId.HasValue)
                {
                    Navigation.NavigateTo("/accessdenied", replace: true);
                    return;
                }

                var resolvedMember = await MemberService.GetMemberByIdAsync(memberId.Value);

                IsAdmin = resolvedMember?.IsAdmin == true;
                AdminState.SetIsAdmin(IsAdmin);
                AdminState.OnChange += HandleAdminStateChanged; // subscribe

                if (resolvedMember == null || resolvedMember.IsAdmin == false)
                {
                    Navigation.NavigateTo("/accessdenied", replace: true);
                    return;
                }

                // set Member reference to resolved member (optional)
                Member = resolvedMember;
            }
            else
            {
                Navigation.NavigateTo("/accessdenied", replace: true);
                return;
            }

            var members = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, null);

            if (members is null || !members.Any())
            {
                Navigation.NavigateTo("/accessdenied", replace: true);
                return;
            }
            else
            {
                Members.AddRange(members);
                AlertService.OnAlert += HandleAlert;
            }
        }
        catch (Exception ex)
        {
            IsAdmin = false;
            AlertService.ShowAlert(ex.Message);
        }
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

    protected bool CanGoToPreviousPage() => CurrentPage > 1;

    protected bool CanGoToNextPage() => CurrentPage < TotalCount;

    protected async void GoToPreviousPage()
    {
        if (CanGoToPreviousPage())
        {
            CurrentPage--;
            await LoadMembers();
        }
    }
    protected async void GoToNextPage()
    {
        if (CanGoToNextPage())
        {
            CurrentPage++;
            await LoadMembers();
        }
    }

    private async Task LoadMembers()
    {
        try
        {
            Members = new List<MemberRead>();
            var members = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, null);
            if (members != null)
            {
                Members.AddRange(members);
            }
            StateHasChanged();
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            StateHasChanged();
        }
    }


    private void HandleAlert(string message)
    {
        IsVisible = true;
        DisplayAlert = true;
        Message = message;
    }

    public async void HandleSearch(string filter)
    {
        try
        {
            var searchedMembers = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, filter);
            Members = (searchedMembers ?? Enumerable.Empty<MemberRead>()).ToList();

            StateHasChanged();
        }
        catch
        {
            Navigation.NavigateTo("/memberlist");
        }
    }

    protected void NavigateToDetails(Guid id)
    {
        Navigation.NavigateTo($"/memberdetail/{id}/edit");
    }

    protected void NavigateToCreate()
    {
        Navigation.NavigateTo("/membercreate");
    }

    public void Dispose()
    {
        // unsubscribe to avoid memory leaks
        AdminState.OnChange -= HandleAdminStateChanged;
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
