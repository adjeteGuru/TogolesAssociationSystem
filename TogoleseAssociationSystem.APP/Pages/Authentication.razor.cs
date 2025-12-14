using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;

namespace TogoleseSolidarity.APP.Pages;

public class AuthenticationComponent : ComponentBase
{
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Parameter]
    public string? Action { get; set; }

    protected override async Task OnInitializedAsync()
    {
        var action = (Action ?? string.Empty).ToLowerInvariant();

        if (action == "login")
        {
            // Redirect to your Login page (or show component), adjust route as needed
            Navigation.NavigateTo("/login");
        }
        else if (action == "logout")
        {
            // Use your custom logout which clears tokens & cookie on API
            await AuthService.LogoutAsync();
            Navigation.NavigateTo("/login", forceLoad: true);
        }
        else
        {
            Navigation.NavigateTo("/", forceLoad: false);
        }
    }
}

