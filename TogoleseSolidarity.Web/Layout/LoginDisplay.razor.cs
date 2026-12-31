using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Layout;

public class LoginDisplayComponent : ComponentBase
{
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public IMemberService MemberService { get; set; } = default!;
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    private Guid loggedMemberId;
    protected ResetPasswordModalComponent? _passwordModal;

    protected async Task BeginChangePassword()
    {
        if (_passwordModal is not null)
        {
            await _passwordModal.ShowAsync();
        }
    }

    protected async Task BeginLogOut()
    {
        await AuthService.LogoutAsync();
        Navigation.NavigateTo("/");
    }

    protected async Task BeginLogIn()
    {
        // Clear authentication state before navigating to login
        await AuthService.LogoutAsync(serverSide: false);
        string uri = "/authentication/login";
        Navigation.NavigateTo(uri, forceLoad: true); // Force navigation to reload the login page
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
            return;

        AuthenticationState authState =
            await AuthStateProvider.GetAuthenticationStateAsync();

        ClaimsPrincipal user = authState.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            return;
        }

        string? memberIdClaim =
            user.Claims.FirstOrDefault(
                c => c.Type == "member_id"
                  || c.Type == "id"
                  || c.Type == "sub")
            ?.Value;

        if (!Guid.TryParse(memberIdClaim, out Guid memberId))
        {
            return;
        }

        loggedMemberId = memberId;

        (bool isCompleted, MemberRead? memberRead) =
            await IsMemberRegistrationComplete(loggedMemberId);

        if (memberRead is null)
            return;

        if (!isCompleted)
        {
            if (!IsCurrentPage("/createmember"))
                RedirectToCreateMemberPage();
            return;
        }

        if (IsCurrentPage("/") || IsCurrentPage("/authentication/login") || IsCurrentPage("/createmember"))
            RedirectToMemberDetailPage(loggedMemberId);
    }

    private async Task<(bool, MemberRead?)> IsMemberRegistrationComplete(Guid? memberId)
    {
        (bool isComplete, MemberRead? member) = await MemberService.IsMemberRegistrationComplete(memberId);
        return (isComplete, member);
    }

    private void RedirectToCreateMemberPage()
    {
        Navigation.NavigateTo("/createmember");
    }

    private void RedirectToMemberDetailPage(Guid id)
    {
        Navigation.NavigateTo($"/memberdetail/{id}/edit");
    }

    private bool IsCurrentPage(string path) =>
        string.Equals(new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/'), path.TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}
