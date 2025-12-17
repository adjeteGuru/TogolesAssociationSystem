using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using System.Security.Claims;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMemberComponent : ComponentBase, IDisposable
{
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;

    // Query-string prefill parameters (supplied when registration redirects)
    [Parameter] [SupplyParameterFromQuery(Name = "email")] public string? PrefillEmail { get; set; }
    [Parameter] [SupplyParameterFromQuery(Name = "firstName")] public string? PrefillFirstName { get; set; }
    [Parameter] [SupplyParameterFromQuery(Name = "lastName")] public string? PrefillLastName { get; set; }

    // Additional prefill fields from registration (excluding password)
    [Parameter] [SupplyParameterFromQuery(Name = "telephone")] public string? PrefillTelephone { get; set; }
    [Parameter] [SupplyParameterFromQuery(Name = "address")] public string? PrefillAddress { get; set; }
    [Parameter] [SupplyParameterFromQuery(Name = "city")] public string? PrefillCity { get; set; }
    [Parameter] [SupplyParameterFromQuery(Name = "postcode")] public string? PrefillPostcode { get; set; }

    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }

    protected bool isSubmitting = false;

    [Parameter] public MemberToAdd? Member { get; set; } = new MemberToAdd();
    private MemberRead MemberRead { get; set; } = new MemberRead();

    private string? givenName;
    private string? surname;
    private string? email;

    protected override async Task OnParametersSetAsync()
    {
        // allow anonymous access to the createmember page (used for registration)
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            // existing authenticated flow: prefill from claims and check existing member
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
                InitializeMemberFromQueryOrClaims();
            }
        }
        else
        {
            // anonymous (registration) flow: show empty form to collect user details
            InitializeMemberFromQueryOrClaims();
        }

        // always subscribe to alerts
        AlertService.OnAlert += HandleAlert;
    }

    private void ExtractUserClaims(ClaimsPrincipal user)
    {
        // Adjust claim types to match your JWT
        email = user.Claims.FirstOrDefault(c => c.Type == "email")?.Value;
        givenName = user.Claims.FirstOrDefault(c => c.Type == "given_name")?.Value;
        surname = user.Claims.FirstOrDefault(c => c.Type == "family_name")?.Value;
        var city = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
        var address = user.Claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
        var postcode = user.Claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;

        Member!.Address = address;
        Member.Postcode = postcode;
        Member.City = city;
        Member.Email = email ?? string.Empty;
    }

    private void InitializeMember()
    {
        Member = new MemberToAdd();
    }

    private void InitializeMemberFromQueryOrClaims()
    {
        // ensure Member exists
        Member ??= new MemberToAdd();

        // prefer authenticated claims (if available) otherwise use query prefill values
        if (!string.IsNullOrEmpty(givenName)) Member.FirstName = givenName;
        else if (!string.IsNullOrEmpty(PrefillFirstName)) Member.FirstName = PrefillFirstName;

        if (!string.IsNullOrEmpty(surname)) Member.LastName = surname;
        else if (!string.IsNullOrEmpty(PrefillLastName)) Member.LastName = PrefillLastName;

        if (!string.IsNullOrEmpty(email)) Member.Email = email;
        else if (!string.IsNullOrEmpty(PrefillEmail)) Member.Email = PrefillEmail;

        // Additional fields from registration (only used when claims not available)
        if (string.IsNullOrEmpty(Member.Telephone) && !string.IsNullOrEmpty(PrefillTelephone))
            Member.Telephone = PrefillTelephone;

        if (string.IsNullOrEmpty(Member.Address) && !string.IsNullOrEmpty(PrefillAddress))
            Member.Address = PrefillAddress;

        if (string.IsNullOrEmpty(Member.City) && !string.IsNullOrEmpty(PrefillCity))
            Member.City = PrefillCity;

        if (string.IsNullOrEmpty(Member.Postcode) && !string.IsNullOrEmpty(PrefillPostcode))
            Member.Postcode = PrefillPostcode;
    }

    protected async Task NavigateToMemberDetails()
    {
        var memberId = await MemberService.CheckExistingMemberByNameAsync(
            Member?.FirstName ?? givenName!,
            Member?.LastName ?? surname!);

        if (memberId != null && memberId != Guid.Empty)
        {
            Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
        }
        else
        {
            // No existing member and user clicked Cancel -> return to login/home page
            Navigation.NavigateTo("/");
        }
    }

    protected async Task Submit()
    {
        isSubmitting = true;

        if (Member == null ||
            string.IsNullOrEmpty(Member.Title) ||
            string.IsNullOrEmpty(Member.NextOfKin) ||
            string.IsNullOrEmpty(Member.Telephone) ||
            string.IsNullOrEmpty(Member.FirstName) ||
            string.IsNullOrEmpty(Member.LastName) ||
            string.IsNullOrEmpty(Member.Email))
        {
            isSubmitting = false;
            return;
        }

        var memberId = await MemberService.CheckExistingMemberByNameAsync(
            Member.FirstName, Member.LastName, Member.Email);

        if (memberId != null && memberId != Guid.Empty)
        {
            Navigation.NavigateTo($"/memberdetail/{memberId}/edit");
            return;
        }

        MemberRead = await MemberService.CreateMemberAsync(Member);

        if (AlertMessage.Contains("401 Unauthorized.") || AlertMessage.Contains("403 Forbidden."))
        {
            Navigation.NavigateTo("/accessdenied");
            return;
        }

        if (MemberRead == null || MemberRead.Id == Guid.Empty)
        {
            isSubmitting = false;
            return;
        }

        AlertMessage = $"{MemberRead.FirstName} {MemberRead.LastName}'s account is created successfully";
        AlertService.ShowAlert(AlertMessage);

        Reset();
        Navigation.NavigateTo($"/memberdetail/{MemberRead.Id}/edit");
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
        StateHasChanged();
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
    }
}

