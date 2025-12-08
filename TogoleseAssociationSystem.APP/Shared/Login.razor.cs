using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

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
    [Inject] public CustomAuthStateProvider CustomAuthStateProvider { get; set; } = default!;
    [Inject] public ITokenStore TokenStore { get; set; } = default!;

    public async Task HandleLogin()
    {
        var success = await AuthService.Login(LoginRequest);
        if (success)
        {
            // Get token from in‑memory store
            var token = TokenStore.AccessToken;

            if (!string.IsNullOrEmpty(token))
            {
                // Notify Blazor auth system
                CustomAuthStateProvider.NotifyUserAuthentication(token);
            }

            NavigationManager.NavigateTo("/");
        }
    }
}

