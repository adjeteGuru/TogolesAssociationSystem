using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class CreateMemberComponent : ComponentBase, IDisposable
{
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = null!;
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;

    // Query-string prefill parameters (supplied when registration redirects)
    [Parameter][SupplyParameterFromQuery(Name = "email")] public string? PrefillEmail { get; set; }
    [Parameter][SupplyParameterFromQuery(Name = "firstName")] public string? PrefillFirstName { get; set; }
    [Parameter][SupplyParameterFromQuery(Name = "lastName")] public string? PrefillLastName { get; set; }

    // Additional prefill fields from registration (excluding password)
    [Parameter][SupplyParameterFromQuery(Name = "telephone")] public string? PrefillTelephone { get; set; }
    [Parameter][SupplyParameterFromQuery(Name = "address")] public string? PrefillAddress { get; set; }
    [Parameter][SupplyParameterFromQuery(Name = "city")] public string? PrefillCity { get; set; }
    [Parameter][SupplyParameterFromQuery(Name = "postcode")] public string? PrefillPostcode { get; set; }

    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }

    protected bool isSubmitting = false;

    [Parameter] public MemberToAdd? Member { get; set; } = new MemberToAdd();
    private MemberRead MemberRead { get; set; } = new MemberRead();

    private string? givenName;
    private string? surname;
    private string? email;
    private string? telephone;
    private string? address;
    private string? city;
    private string? postcode;

    // New: cache logged-in member id if present in claims
    private Guid? loggedMemberId;
    private readonly bool isCompleted;
    private MemberRead memberRead = new();

    protected override async Task OnParametersSetAsync()
    {
        // allow anonymous access to the createmember page (used for registration)
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        if (user.Identity?.IsAuthenticated == true)
        {
            // existing authenticated flow: prefill from claims and check existing member
            ExtractUserClaims(user);

           
            (var isCompleted, memberRead) = await IsMemberRegistrationComplete(loggedMemberId);

            if (isCompleted)
            {
                Navigation.NavigateTo($"/memberdetail/{loggedMemberId}/edit");
                return;
            }

            if (memberRead.Id != Guid.Empty && isCompleted)
            {
                Navigation.NavigateTo($"/memberdetail/{memberRead.Id}/edit");
                return;
            }

            InitializeMemberFromQueryOrClaims();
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
        city = user.Claims.FirstOrDefault(c => c.Type == "city")?.Value;
        address = user.Claims.FirstOrDefault(c => c.Type == "streetAddress")?.Value;
        postcode = user.Claims.FirstOrDefault(c => c.Type == "postalCode")?.Value;
        Member.Telephone = telephone;
        Member!.Address = address;
        Member.Postcode = postcode;
        Member.City = city;
        Member.Email = email ?? string.Empty;

        // Attempt to parse a member id from common claim names (sub, id, member_id, nameidentifier)
        var idCandidates = new[] { "member_id", "memberId", "id", "sub", ClaimTypes.NameIdentifier };
        foreach (var claimName in idCandidates)
        {
            var claimValue = user.Claims.FirstOrDefault(c => string.Equals(c.Type, claimName, StringComparison.OrdinalIgnoreCase))?.Value;
            if (!string.IsNullOrEmpty(claimValue) && Guid.TryParse(claimValue, out var g))
            {
                loggedMemberId = g;
                break;
            }
        }
    }

    private async Task<(bool, MemberRead)> IsMemberRegistrationComplete(Guid? memberId)
    {
        var (isComplete, member) = await MemberService.IsMemberRegistrationComplete(memberId);
        return (isComplete, member);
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
        //
        if (!string.IsNullOrEmpty(email)) Member.Telephone = telephone;
        else if (!string.IsNullOrEmpty(PrefillEmail)) Member.Telephone = PrefillTelephone;

        if (!string.IsNullOrEmpty(email)) Member.Address = city;
        else if (!string.IsNullOrEmpty(PrefillEmail)) Member.City = PrefillCity;

        if (!string.IsNullOrEmpty(email)) Member.City = address;
        else if (!string.IsNullOrEmpty(PrefillEmail)) Member.Address = PrefillAddress;

        if (!string.IsNullOrEmpty(email)) Member.Postcode = postcode;
        else if (!string.IsNullOrEmpty(PrefillEmail)) Member.Postcode = PrefillPostcode;
    }

    protected void NavigateToMemberDetails()
    {
        // Prefer claimed member id when available
        if (loggedMemberId.HasValue && loggedMemberId.Value != Guid.Empty)
        {
            Navigation.NavigateTo($"/memberdetail/{loggedMemberId}/edit");
            return;
        }

        if (memberRead.Id != Guid.Empty)
        {
            Navigation.NavigateTo($"/memberdetail/{memberRead.Id}/edit");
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

        // Prefer claimed member id
        if (loggedMemberId.HasValue && loggedMemberId.Value != Guid.Empty && isCompleted)
        {
            Navigation.NavigateTo($"/memberdetail/{loggedMemberId}/edit");
            return;
        }
        //since memberId is null then create or update member details
        MemberRead = await MemberService.CreateMemberAsync(Member);

             if (MemberRead.Id != Guid.Empty)
        {
            Navigation.NavigateTo($"/memberdetail/{MemberRead.Id}/edit");
            return;
        }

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
        GC.SuppressFinalize(this);
    }
}

