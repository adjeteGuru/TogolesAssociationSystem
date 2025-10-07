using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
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
    public IAlertService AlertService { get; set; }

    [Parameter]
    public bool DisplayAlert { get; set; }


    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    public List<MemberRead>? Members { get; set; }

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
        if (Members == null || !Members.Any())
        {
            return [];
        }
        return Members.Skip((CurrentPage - 1) * ItemsPerPage).Take(ItemsPerPage).ToList();
    }

    //protected override async Task OnInitializedAsync()
    //{
    //    var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
    //    var user = authState.User;

    //    if (!user.Identity.IsAuthenticated || !user.IsInRole("AdminPrivilege"))
    //    {
    //        NavigationManager.NavigateTo("/accessdenied");
    //    }
    //}

    protected override async Task OnInitializedAsync()
    {
        Members = [];
        try
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity?.IsAuthenticated == true)
            {
                var name = user.Claims.FirstOrDefault(c => c.Type == "name")?.Value;
                var memberId = await MemberService.CheckExistingMemberByNameAsync(
                    Member?.FirstName ?? name?.Split(' ').FirstOrDefault(),
                    Member?.LastName ?? name?.Split(' ').Skip(1).FirstOrDefault()
                );
            }

            var members = await MemberService.GetMembersAsync(CurrentPage, ItemsPerPage, null);

            if (members is null || !members.Any())
            {
                Navigation.NavigateTo("/accessdenied");
            }
            else
            {           
                Members.AddRange(members);
                AlertService.OnAlert += HandleAlert;
            }
        }
        catch (Exception ex)
        {
            AlertService.ShowAlert(ex.Message);
        }
    }

    //private string UnAuthDisplayAlert()
    //{
    //    if (AlertMessage.Contains("401 Unauthorized."))
    //    {
    //        return $"{AlertMessage}{AlertType.Warning}";
    //    }
    //    else if (AlertMessage.Contains("403 Forbidden."))
    //    {
    //        return $"{AlertMessage}{AlertType.Danger}";
    //    }
    //    return $"success {AlertType.Success}";
    //}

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
        Navigation.NavigateTo("/membercreate");
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
