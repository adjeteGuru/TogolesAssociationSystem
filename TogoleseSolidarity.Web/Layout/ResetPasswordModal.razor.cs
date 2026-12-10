using FluentValidation;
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
    public List<string> ValidationErrors { get; set; } = new();
    public ResetRequestModel Model { get; set; } = new();
    public bool ShowNewPassword { get; set; } = false;
    public bool ShowConfirmPassword { get; set; } = false;
    public int PasswordStrength { get; set; } = 0;

    [Inject]
    public IAuthService AuthService { get; set; } = default!;
    
    [Inject]
    public IAlertService AlertService { get; set; } = default!;
    
    [Inject]
    public IValidator<ResetRequestModel> Validator { get; set; } = default!;


    // Show the modal (awaiting StateHasChanged ensures the DOM updates)
    public async Task ShowAsync(string email = "")
    {
        Model.Email = email ?? string.Empty;
        Model.CurrentPassword = string.Empty;
        Model.NewPassword = string.Empty;
        Model.ConfirmPassword = string.Empty;
        ErrorMessage = null;
        ValidationErrors.Clear();
        ShowNewPassword = false;
        ShowConfirmPassword = false;
        PasswordStrength = 0;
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

    protected void ToggleNewPasswordVisibility()
    {
        ShowNewPassword = !ShowNewPassword;
    }

    protected void ToggleConfirmPasswordVisibility()
    {
        ShowConfirmPassword = !ShowConfirmPassword;
    }

    protected void OnPasswordInput(ChangeEventArgs e)
    {
        var password = e.Value?.ToString() ?? string.Empty;
        Model.NewPassword = password;
        PasswordStrength = CalculatePasswordStrength(password);
    }

    private int CalculatePasswordStrength(string password)
    {
        if (string.IsNullOrEmpty(password)) return 0;

        int strength = 0;
        if (password.Length >= 8) strength++;
        if (password.Any(char.IsUpper)) strength++;
        if (password.Any(char.IsLower)) strength++;
        if (password.Any(char.IsDigit)) strength++;
        if (password.Any(ch => !char.IsLetterOrDigit(ch))) strength++;

        return strength;
    }

    protected string GetPasswordStrengthClass()
    {
        return PasswordStrength switch
        {
            1 => "bg-danger",
            2 => "bg-warning",
            3 => "bg-info",
            4 => "bg-primary",
            5 => "bg-success",
            _ => "bg-secondary"
        };
    }

    protected string GetPasswordStrengthText()
    {
        return PasswordStrength switch
        {
            1 => "Very Weak",
            2 => "Weak",
            3 => "Fair",
            4 => "Strong",
            5 => "Very Strong",
            _ => "Enter password"
        };
    }

    protected async Task HandleRequestAsync()
    {
        if (_isBusy) return;

        _isBusy = true;
        ErrorMessage = null;
        ValidationErrors.Clear();
        await InvokeAsync(StateHasChanged);

        try
        {
            // Validate using FluentValidation
            var validationResult = await Validator.ValidateAsync(Model);

            if (!validationResult.IsValid)
            {
                ValidationErrors = validationResult.Errors
                    .Select(e => e.ErrorMessage)
                    .ToList();
                return;
            }

            var ok = await AuthService.ResetPasswordAsync(Model);

            if (ok)
            {
                ErrorMessage = "Password changed successfully.";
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
                ErrorMessage = "For your security, password changes require you to be signed in. If you cannot sign in, contact an administrator for account recovery.";
            }
        }
        finally
        {
            _isBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }
}
