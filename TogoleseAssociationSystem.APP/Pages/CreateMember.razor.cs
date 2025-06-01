using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMemberComponent : ComponentBase, IDisposable
{
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }
    public EditContext? EditContext { get; set; }
    public MemberToAdd? Member { get; set; }
    private string? givenName;
    private string? surname;
    private string? email;
    //public bool IsMemberDetailsUpdated { get; set; } = false;

    protected override async Task OnInitializedAsync()
    {
        Member ??= new MemberToAdd();
        EditContext = new EditContext(Member);

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            email = user.Claims.FirstOrDefault(c => c.Type == "emails")?.Value?.Trim('[', ']');
            givenName = user.Claims.FirstOrDefault(c => c.Type == "given_name")?.Value;
            surname = user.Claims.FirstOrDefault(c => c.Type == "family_name")?.Value;
            var city = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
            var address = user.Claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
            var postcode = user.Claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;

            var memberId = await MemberService.CheckExistingMemberByNameAsync(
                Member?.FirstName ?? givenName!,
                Member?.LastName ?? surname!,
                Member?.Email ?? email);

            if (memberId != null && memberId != Guid.Empty)
            {
                Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
            }
            else
            {
                var sanitizedEmail = email?.Trim('"') ?? string.Empty;
                Member!.FirstName = givenName;
                Member.LastName = surname;
                Member.Address = address;
                Member.Postcode = postcode;
                Member.City = city;
                Member.Email = sanitizedEmail;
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

        //IsMemberDetailsUpdated = true;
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
