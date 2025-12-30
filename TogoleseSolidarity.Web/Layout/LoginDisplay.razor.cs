using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.Auth;

namespace TogoleseSolidarity.Web.Layout;

public class LoginDisplayComponent : ComponentBase
{
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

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

            if (user.Identity?.IsAuthenticated == true)
            {
                RedirectToCreateMemberPage();
            }
        }
    }

    private void RedirectToCreateMemberPage()
    {
        Navigation.NavigateTo("/createmember");
    }
}
