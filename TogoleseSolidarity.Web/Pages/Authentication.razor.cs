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

    // bind target for the modal visibility
    public bool IsModalVisible { get; set; } = true;

    public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();

    protected bool IsProcessing;
    protected string? Error;
    protected bool RequiresPasswordChange;

    protected override async Task OnParametersSetAsync()
    {
        // ensure modal opens when route indicates login; query changes also re-run this
        if (string.Equals(Action, "login", StringComparison.OrdinalIgnoreCase))
        {
            IsModalVisible = true;
        }

        if (string.Equals(Action, "logout", StringComparison.OrdinalIgnoreCase))
        {
            IsProcessing = true;

            try
            {
                await AuthService.LogoutAsync();
            }
            catch (Exception ex)
            {
                // Optional logging
                Error = ex.Message;
            }
            finally
            {
                IsProcessing = false;

                // Always leave the logout page
                Navigation.NavigateTo("/", true);
            }
        }
    }

    protected async Task HandleValidSubmit()
    {
        Error = null;
        IsProcessing = true;

        try
        {
            bool ok = await AuthService.Login(MemberLogin);
            IsProcessing = false;

            if (ok)
            {
                Navigation.NavigateTo("/createmember");
            }
            else if (AuthService.PasswordChangeRequired)
            {
                RequiresPasswordChange = true;
                IsModalVisible = true;
            }
            else
            {
                Error = AuthService.LastLoginError ?? "The email or password is incorrect. Please try again.";
                IsModalVisible = true;
            }
        }
        catch (HttpRequestException)
        {
            IsProcessing = false;
            Error = "Cannot reach the login service. Please refresh and try again later.";
            IsModalVisible = true;
        }
        catch (Exception)
        {
            IsProcessing = false;
            Error = "Login could not be completed. Please try again.";
            IsModalVisible = true;
        }
    }

    protected void HandleTemporaryPasswordChanged()
    {
        RequiresPasswordChange = false;
        Navigation.NavigateTo("/createmember");
    }
}
