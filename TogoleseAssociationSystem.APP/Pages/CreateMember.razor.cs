using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMemberComponent : ComponentBase
{

    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; }

    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Parameter]
    public bool DisplayAlert { get; set; }

    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    [Parameter]
    public bool IsVisible { get; set; }

    public EditContext EditContext { get; set; }

    public MemberToAdd Member { get; set; } = new MemberToAdd();

    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            // use email or name claim to check for existing member
            var email = user.Claims.FirstOrDefault(c => c.Type == "emails")?.Value;
            var name = user.Claims.FirstOrDefault(c => c.Type == "name")?.Value;

            // Try to retrieve member by name
            var memberId = await MemberService.CheckExistingMemberByNameAsync(
                Member?.FirstName ?? name?.Split(' ').FirstOrDefault(),
                Member?.LastName ?? name?.Split(' ').Skip(1).FirstOrDefault()
            );

            if (memberId != null && memberId != Guid.Empty)
            {
                Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
            }

            else
            {
                // stay on CreateMember for registration
                Member.FirstName = name?.Split(' ').FirstOrDefault();
                Member.LastName = name?.Split(' ').Skip(1).FirstOrDefault();
                Member.Telephone = user.Claims.FirstOrDefault(c => c.Type == "phone_number")?.Value;
                Member.Address = user.Claims.FirstOrDefault(c => c.Type == "address")?.Value;
                Member.Postcode = user.Claims.FirstOrDefault(c => c.Type == "postcode")?.Value;
                Member.City = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
            }
        }
        else
        {
            // Not authenticated, redirect to login
            Navigation.NavigateTo("/login");
            return;
        }

        EditContext = new EditContext(Member);
        AlertService.OnAlert += HandleAlert;
    }

    protected void NavigateToHome()
    {
        Navigation.NavigateTo("/memberlist");
    }

    protected async Task Submit()
    {
        var member = await MemberService.CreateMemberAsync(Member);
        if (member == null)
        {
            return;
        }

        AlertMessage = $"{member.FirstName} {member.LastName}'s account is created successfully";

        AlertService.ShowAlert(AlertMessage);

        Reset();
    }




    private void Reset()
    {
        Member = new MemberToAdd();
        StateHasChanged();
    }

    private void HandleAlert(string message)
    {
        DisplayAlert = true;
        AlertMessage = message;
    }

    private void UnsubscribeAlert()
    {
        AlertService.OnAlert -= HandleAlert;
    }
}
