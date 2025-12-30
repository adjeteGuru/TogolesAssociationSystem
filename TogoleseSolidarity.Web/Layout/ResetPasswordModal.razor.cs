using Microsoft.AspNetCore.Components;
using System.ComponentModel.DataAnnotations;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Layout;

public class ResetPasswordModalComponent : ComponentBase
{
    protected bool _visible;
    protected bool _isBusy;
    protected bool _isError;
    protected string? _message;
    //protected ResetRequestModel _model = new();
    public ResetRequestModel _model { get; set; } = new();

    [Inject]
    public IAuthService AuthService { get; set; } = default!;
    [Inject]
    public IAlertService AlertService { get; set; } = default!;


    // Show the modal (awaiting StateHasChanged ensures the DOM updates)
    public async Task ShowAsync(string email = "")
    {
        _model.Email = email ?? string.Empty;
        _model.NewPassword = string.Empty;
        _model.ConfirmPassword = string.Empty;
        _message = null;
        _isError = false;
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
        _message = null;
        _isError = false;
        await InvokeAsync(StateHasChanged);

        try
        {
            if (string.IsNullOrWhiteSpace(_model.Email) ||
                string.IsNullOrWhiteSpace(_model.NewPassword) ||
                _model.NewPassword != _model.ConfirmPassword)
            {
                _isError = true;
                _message = "Please enter a valid email and matching passwords.";
                return;
            }
            var ok = await AuthService.ResetPasswordAsync(_model);

            //var ok = await AuthService.ResetPasswordAsync(new ResetRequestModel
            //{
            //    Email = _model.Email,
            //    NewPassword = _model.NewPassword,
            //    ConfirmPassword = _model.ConfirmPassword
            //});

            if (ok)
            {
                _message = "Password updated successfully. Please sign in with your new password.";
                AlertService.ShowAlert(_message);
                _visible = false;
                await InvokeAsync(StateHasChanged);
                await Task.Yield();
            }
            else
            {
                _isError = true;
                _message = "Unable to reset password. Please contact support.";
            }
        }
        finally
        {
            _isBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }
}
