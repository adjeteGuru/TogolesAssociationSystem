using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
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
    private readonly bool isCompleted;
    private MemberRead memberRead = new();

    protected async Task BeginLogOut()
    {
        await AuthService.LogoutAsync();
        Navigation.NavigateTo("/");
    }

    public void BeginLogIn()
    {
        // Clear authentication state before navigating to login
        AuthService.LogoutAsync(serverSide: false).Wait(); // Ensure local state is cleared
        var uri = $"/authentication/login?ts={DateTime.UtcNow.Ticks}";
        Navigation.NavigateTo(uri, forceLoad: true); // Force navigation to reload the login page
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {

        if (firstRender)
        {
            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            var memberIdClaim = user.Claims.FirstOrDefault(c => c.Type == "member_id" || c.Type == "id" || c.Type == "sub")?.Value;
            if (!string.IsNullOrEmpty(memberIdClaim) && Guid.TryParse(memberIdClaim, out var memberId))
            {
                loggedMemberId = memberId;
            }

            (var isCompleted, memberRead) = await IsMemberRegistrationComplete(loggedMemberId);

            if (user.Identity?.IsAuthenticated == true && !isCompleted)
            {
                RedirectToCreateMemberPage();
            }
            if (user.Identity?.IsAuthenticated == true && isCompleted)
            {
                RedirectToMemberDetailPage(loggedMemberId);
            }
        }
    }

    private async Task<(bool, MemberRead)> IsMemberRegistrationComplete(Guid? memberId)
    {
        var (isComplete, member) = await MemberService.IsMemberRegistrationComplete(memberId);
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
}
