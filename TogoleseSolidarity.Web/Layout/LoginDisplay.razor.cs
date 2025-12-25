using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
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
        // Append a small unique query so navigation changes the URL every time
        // This forces the Router to run and lets the Authentication page reopen the modal
        var uri = $"/authentication/login?ts={DateTime.UtcNow.Ticks}";
        Navigation.NavigateTo(uri);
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
