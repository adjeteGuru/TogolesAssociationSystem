using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Pages;

public class AuthenticationComponent : ComponentBase
{
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    
    [Inject] public IAuthService AuthService { get; set; } = default!;
    
    [Parameter]
    public string? Action { get; set; }

    public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();

    protected bool IsProcessing;
    protected string? Error;

    protected override async Task OnParametersSetAsync()
    {
        if (string.Equals(Action, "logout", StringComparison.OrdinalIgnoreCase))
        {
            IsProcessing = true;
            await AuthService.LogoutAsync();
            IsProcessing = false;
            Navigation.NavigateTo("/");
        }
    }

    protected async Task HandleValidSubmit()
    {
        Error = null;
        IsProcessing = true;

        var ok = await AuthService.Login(MemberLogin);
        IsProcessing = false;

        if (ok)
        {
            Navigation.NavigateTo("/createmember");
        }
        else
        {
            Error = "Invalid username or password.";
        }
    }

    //protected override async Task OnInitializedAsync()
    //{
    //    var action = (Action ?? string.Empty).ToLowerInvariant();

    //    if (action == "login")
    //    {
    //        // Redirect to your Login page (or show component), adjust route as needed
    //        Navigation.NavigateTo("/login");
    //    }
    //    else if (action == "logout")
    //    {
    //        // Use your custom logout which clears tokens & cookie on API
    //        await AuthService.LogoutAsync();
    //        Navigation.NavigateTo("/login", forceLoad: true);
    //    }
    //    else
    //    {
    //        Navigation.NavigateTo("/", forceLoad: false);
    //    }
    //}
}

