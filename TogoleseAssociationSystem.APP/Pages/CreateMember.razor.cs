using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMemberComponent : ComponentBase, IDisposable
{
    [Inject] public AuthenticationStateProvider AuthenticationState { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }
    protected bool isSubmitting = false;

    [Parameter]
    public MemberToAdd? Member { get; set; }
    private MemberRead memberRead { get; set; } = new MemberRead();

    private string? givenName;
    private string? surname;
    private string? email;

    protected override async Task OnParametersSetAsync()
    {
        Member = new MemberToAdd();

        var authState = await AuthenticationState.GetAuthenticationStateAsync();
        var user = authState.User;

        if (!user.Identity?.IsAuthenticated == true)
        {
            Navigation.NavigateTo("/login");
            return;
        }

        ExtractUserClaims(user);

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
            InitializeMember();
        }

        AlertService.OnAlert += HandleAlert;
    }

    private void ExtractUserClaims(ClaimsPrincipal user)
    {
        email = user.Claims.FirstOrDefault(c => c.Type == "emails")?.Value?.Trim('[', ']');
        givenName = user.Claims.FirstOrDefault(c => c.Type == "given_name")?.Value;
        surname = user.Claims.FirstOrDefault(c => c.Type == "family_name")?.Value;
        var city = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
        var address = user.Claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
        var postcode = user.Claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;

        Member!.Address = address;
        Member.Postcode = postcode;
        Member.City = city;
        Member.Email = email?.Trim('"') ?? string.Empty;
    }

    private void InitializeMember()
    {
        Member.FirstName = givenName;
        Member.LastName = surname;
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
        isSubmitting = true;

        if (Member == null || string.IsNullOrEmpty(Member.Title) || string.IsNullOrEmpty(Member.NextOfKin) || string.IsNullOrEmpty(Member.Telephone) || (string.IsNullOrEmpty(Member.FirstName) || string.IsNullOrEmpty(Member.LastName) || string.IsNullOrEmpty(Member.Email)))
        {
            return;
        }
        var memberId = await MemberService.CheckExistingMemberByNameAsync(
           Member?.FirstName ?? givenName!,
           Member?.LastName ?? surname!);
        if (memberId != null)
        {
            Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
            return;
        }

        memberRead = await MemberService.CreateMemberAsync(Member);
        if (AlertMessage.Contains("401 Unauthorized.") || AlertMessage.Contains("403 Forbidden."))
        {
            Navigation.NavigateTo("/accessdenied");
            return;
        }
        if (memberRead?.Id == Guid.Empty || memberRead is null)
        {
            return;
        }

        AlertMessage = $"{memberRead.FirstName} {memberRead.LastName}'s account is created successfully";
        AlertService.ShowAlert(AlertMessage);

        Reset();
        Navigation.NavigateTo($"/memberdetail/{memberRead.Id}/edit");
    }

    private void Reset()
    {
        Member = new MemberToAdd();
        isSubmitting = false;
        StateHasChanged();
    }

    private void HandleAlert(string message)
    {
        DisplayAlert = true;
        AlertMessage = message;
    }
    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
