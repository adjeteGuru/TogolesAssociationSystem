using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMemberComponent : ComponentBase, IDisposable
{
    [Inject] AuthenticationStateProvider AuthenticationState { get; set; }
    [Inject] public NavigationManager Navigation { get; set; }
    [Inject] public IMemberService MemberService { get; set; }
    [Inject] public IJSRuntime JSRuntime { get; set; }
    [Inject] public IAlertService AlertService { get; set; }
    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }
    public EditContext EditContext { get; set; }
    public MemberToAdd Member { get; set; }
    private string? givenName;
    private string? surname;

    protected override async Task OnInitializedAsync()
    {
        Member ??= new MemberToAdd();
        EditContext = new EditContext(Member);

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            var email = user.Claims.FirstOrDefault(c => c.Type == "emails")?.Value;
            givenName = user.Claims.FirstOrDefault(c => c.Type == "given_name")?.Value;
            surname = user.Claims.FirstOrDefault(c => c.Type == "family_name")?.Value;
            var city = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
            var address = user.Claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
            var postcode = user.Claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;

            var memberId = await MemberService.CheckExistingMemberByNameAsync(
                Member?.FirstName ?? givenName!,
                Member?.LastName ?? surname!);

            if (memberId != null && memberId != Guid.Empty)
            {
                Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
            }
            else
            {
                Member!.FirstName = givenName;
                Member.LastName = surname;
                Member.Address = address;
                Member.Postcode = postcode;
                Member.City = city;
            }
        }
        else
        {
            Navigation.NavigateTo("/login");
            return;
        }

        AlertService.OnAlert += HandleAlert;
    }

    protected override void OnParametersSet()
    {
        Member ??= new MemberToAdd();
    }

    protected async void NavigateToMemberDetails()
    {
        var memberId = await MemberService.CheckExistingMemberByNameAsync(
            Member?.FirstName ?? givenName!,
            Member?.LastName ?? surname!);
        Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
    }

    protected async Task Submit()
    {
        var newMember = await MemberService.CreateMemberAsync(Member);
        if (newMember == null || newMember.Id == Guid.Empty)
        {
            return;
        }

        AlertMessage = $"{newMember.FirstName} {newMember.LastName}'s account is created successfully";
        AlertService.ShowAlert(AlertMessage);

        Reset();
        Navigation.NavigateTo($"/memberdetail/{newMember.Id}/edit");
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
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
}
