using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Layout;

public class ResetPasswordModalComponent : ComponentBase
{
    protected bool _visible;
    protected bool _isBusy;
    public string? ErrorMessage { get; set; }
    public ResetRequestModel Model { get; set; } = new();

    [Inject]
    public IAuthService AuthService { get; set; } = default!;
    [Inject]
    public IAlertService AlertService { get; set; } = default!;


    // Show the modal (awaiting StateHasChanged ensures the DOM updates)
    public async Task ShowAsync(string email = "")
    {
        Model.Email = email ?? string.Empty;
        Model.NewPassword = string.Empty;
        Model.ConfirmPassword = string.Empty;
        ErrorMessage = null;
        _visible = true;
        await InvokeAsync(StateHasChanged);
        await Task.Yield(); // give renderer a micro-yield so DOM is ready for user
    }

    // Close the modal and update render state (no JS required)
    public async Task CloseAsync()
    {
        _visible = false;
        await InvokeAsync(StateHasChanged);
        await Task.Yield(); // allow render to complete
    }

    protected async Task HandleRequestAsync()
    {
        if (_isBusy) return;

        _isBusy = true;
        ErrorMessage = null;
        await InvokeAsync(StateHasChanged);

        try
        {
            if (string.IsNullOrWhiteSpace(Model.Email) ||
                string.IsNullOrWhiteSpace(Model.NewPassword) ||
                Model.NewPassword != Model.ConfirmPassword)
            {
                ErrorMessage = "Please enter a valid email and matching passwords.";
                return;
            }
            var ok = await AuthService.ResetPasswordAsync(Model);

            if (ok)
            {
                ErrorMessage = "Password updated successfully! Redirecting to login page to sign in with your new password.";
                AlertService.ShowAlert(ErrorMessage); // Notify user with an alert
                await InvokeAsync(StateHasChanged);
                
                // Wait for a short delay to allow the user to see the message
                await Task.Delay(2000);
                
                _visible = false;
                await InvokeAsync(StateHasChanged);
                await Task.Yield();
            }
            else
            {
                ErrorMessage = "Unable to reset password. Please contact support.";
            }
        }
        finally
        {
            _isBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }
}
