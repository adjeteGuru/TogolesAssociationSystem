using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace TogoleseSolidarity.APP.Shared;

public class LoginDisplayComponent : ComponentBase
{
    [Inject]
    private NavigationManager NavigationManager { get; set; } = default!;


    [Inject]
    AuthenticationStateProvider AuthenticationState { get; set; }

    public void BeginLogOut()
    {
        NavigationManager.NavigateToLogout("authentication/logout");
    }

    public void BeginLogIn()
    {
        InteractiveRequestOptions requestOptions =
            new()
            {
                Interaction = InteractionType.SignIn,
                ReturnUrl = NavigationManager.Uri,
            };

        requestOptions.TryAddAdditionalParameter("prompt", "login");
        requestOptions.TryAddAdditionalParameter("loginHint", string.Empty);

        NavigationManager.NavigateToLogin("authentication/login", requestOptions);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            var authState = await AuthenticationState.GetAuthenticationStateAsync();
            var user = authState.User;

            if (user.Identity?.IsAuthenticated == true)
            {
                RedirectToCreateMemberPage();
            }
        }
    }

    private void RedirectToCreateMemberPage()
    {
        NavigationManager.NavigateTo("/createmember");
    }

    private void RedirectToAboutUsPage()
    {
        NavigationManager.NavigateTo("/aboutus");
    }
}
