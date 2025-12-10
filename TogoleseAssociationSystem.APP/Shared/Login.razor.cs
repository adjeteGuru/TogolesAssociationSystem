using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using Microsoft.AspNetCore.Components.Authorization;

namespace TogoleseSolidarity.APP.Shared;

public class LoginComponent : ComponentBase
{
    // Initialize to avoid null reference
    public MemberLoginRequest LoginRequest { get; set; } = new MemberLoginRequest
    {
        Email = string.Empty,
        Password = string.Empty
    };

    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

    public async Task BeginLogin()
    {
        var success = await AuthService.Login(LoginRequest);
        if (success)//need attention
        {
            NavigationManager.NavigateTo("/createmember", forceLoad: true);
        }
    }

    public async Task BeginLogout()
    {
        await AuthService.LogoutAsync();
        NavigationManager.NavigateTo("/login", forceLoad: true);
    }

    //protected override async Task OnAfterRenderAsync(bool firstRender)
    //{
    //    if (firstRender)
    //    {
    //        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
    //        var user = authState.User;

    //        if (user.Identity?.IsAuthenticated == true)
    //        {
    //            NavigationManager.NavigateTo("/createmember");
    //        }
    //    }
    //}
}
