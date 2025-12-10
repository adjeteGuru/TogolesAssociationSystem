using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Shared;

public class LoginDisplayComponent : ComponentBase
{
    [Inject] private NavigationManager NavigationManager { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] private IAuthService AuthService { get; set; } = default!;

    public async Task BeginLogIn(string email, string password)
    {
        var success = await AuthService.Login(new MemberLoginRequest { Email = email, Password = password });
        if (success)
        {
            NavigationManager.NavigateTo("/createmember", forceLoad: true);
        }
    }

    public async Task BeginLogOut()
    {
        await AuthService.LogoutAsync();
        NavigationManager.NavigateTo("/login", forceLoad: true);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var authState = await AuthStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity?.IsAuthenticated == true)
            {
                NavigationManager.NavigateTo("/createmember");
            }
        }
    }
}


//public class LoginDisplayComponent : ComponentBase
//{
//    [Inject]
//    private NavigationManager NavigationManager { get; set; } = default!;

//    [Inject]
//    AuthenticationStateProvider AuthenticationState { get; set; }

//    public void BeginLogOut()
//    {
//        NavigationManager.NavigateToLogout("authentication/logout");
//    }

//    public void BeginLogIn()
//    {
//        StateHasChanged();
//        InteractiveRequestOptions requestOptions = new()
//        {
//            Interaction = InteractionType.SignIn,
//            ReturnUrl = NavigationManager.Uri,
//        };

//        requestOptions.TryAddAdditionalParameter("prompt", "login");
//        requestOptions.TryAddAdditionalParameter("loginHint", string.Empty);

//        NavigationManager.NavigateToLogin("authentication/login", requestOptions);
//    }

//    protected override async Task OnAfterRenderAsync(bool firstRender)
//    {
//        if (firstRender)
//        {
//            var authState = await AuthenticationState.GetAuthenticationStateAsync();
//            var user = authState.User;

//            if (user.Identity?.IsAuthenticated == true)
//            {
//                RedirectToCreateMemberPage();
//            }
//        }
//    }

//    private void RedirectToCreateMemberPage()
//    {
//        NavigationManager.NavigateTo("/createmember");
//    }
//}
