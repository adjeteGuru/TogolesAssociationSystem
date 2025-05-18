using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MemberListComponent : ComponentBase
{

    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Parameter]
    public bool DisplayAlert { get; set; }

    public MembershipContributionReadDto MembershipContributionRead { get; set; }

    public EventCallback<List<MemberRead>> OnMemberSearched { get; set; }

    protected List<MemberRead>? Members;

    public MemberRead Member { get; set; } = new MemberRead();

    public string? ErrorMessage { get; set; }

    [Parameter]
    public string? Message { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    protected int CurrentPage { get; set; } = 1;

    protected int ItemsPerPage { get; set; } = 10;

    protected int TotalCount { get; set; } = 100;

    protected List<MemberRead> GetPagedMembers()
    {
        return Members.Skip((CurrentPage - 1) * ItemsPerPage).Take(ItemsPerPage).ToList();
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;
            foreach (var claim in user.Claims)
            {
                Console.WriteLine($"{claim.Type}: {claim.Value}");
            }
            bool isAdmin = user.Claims.Any(c => c.Type == "roles" && c.Value == "Administrator");
            bool isAdmin2 = user.Claims.Any(c => c.Type == "roles" && c.Value == "Application Administrator");



            if (user.Identity?.IsAuthenticated == true)
            {
                // use email or name claim to check for existing member
                var email = user.Claims.FirstOrDefault(c => c.Type == "emails")?.Value;
                var name = user.Claims.FirstOrDefault(c => c.Type == "name")?.Value;
                //var isAdmin = user.Claims.FirstOrDefault(c => c.Type == "isAdmin")?.Value;
                //bool isAdmin = user.IsInRole("Administrator");


                // Try to retrieve member by name
                var memberId = await MemberService.CheckExistingMemberByNameAsync(
                    Member?.FirstName ?? name?.Split(' ').FirstOrDefault(),
                    Member?.LastName ?? name?.Split(' ').Skip(1).FirstOrDefault()
                );
            }
                //
                Members = new List<MemberRead>();
            var members = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, null);
            Members.AddRange(members);
            AlertService.OnAlert += HandleAlert;
        }
        catch (Exception ex)
        {
            AlertService.ShowAlert(ex.Message);
        }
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
            Members.AddRange(members);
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
            Members = searchedMembers.ToList();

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
        //check if member is an admin before allowing to create a new member
        Navigation.NavigateTo("/membercreate");
    }

    private void Unsuscribe()
    {
        AlertService.OnAlert -= HandleAlert;
    }
}
