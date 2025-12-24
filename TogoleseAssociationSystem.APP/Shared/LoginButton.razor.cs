using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.Auth;

namespace TogoleseSolidarity.APP.Shared;

public class LoginButtonComponent : ComponentBase
{
    protected LoginModal? LoginModal;

    [Inject] private IAuthService AuthService { get; set; } = default!;
    [Inject] private AuthenticationStateProvider AuthStateProvider { get; set; } = default!;

    private bool IsAuthenticated;
    public string PrimaryLabel => IsAuthenticated ? "Logout" : "Log in";

    // keep a delegate reference so we can unsubscribe
    private AuthenticationStateChangedHandler? _authStateChangedHandler;

    protected override async Task OnInitializedAsync()
    {
        var state = await AuthStateProvider.GetAuthenticationStateAsync();
        IsAuthenticated = state.User.Identity?.IsAuthenticated == true;

        _authStateChangedHandler = async (task) =>
        {
            var s = await task;
            IsAuthenticated = s.User.Identity?.IsAuthenticated == true;
            await InvokeAsync(StateHasChanged);
        };

        AuthStateProvider.AuthenticationStateChanged += _authStateChangedHandler;
    }

    public void Dispose()
    {
        if (_authStateChangedHandler != null)
        {
            AuthStateProvider.AuthenticationStateChanged -= _authStateChangedHandler;
            _authStateChangedHandler = null;
        }
    }

    public async Task OnPrimaryClick()
    {
        // Re-check the current auth state right before acting to avoid stale state
        var currentState = await AuthStateProvider.GetAuthenticationStateAsync();
        var currentlyAuthenticated = currentState.User.Identity?.IsAuthenticated == true;

        if (currentlyAuthenticated)
        {
            await AuthService.LogoutAsync();
        }
        else
        {
            if (LoginModal != null)
            {
                await LoginModal.Show();
            }
        }
    }
}
