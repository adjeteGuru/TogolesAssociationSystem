using FluentValidation;
using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout;

public class AuthModalComponent : ComponentBase
{
    [Inject] public IValidator<MemberLoginRequest> Validator { get; set; } = default!;
    [Inject] public IAuthService AuthService { get; set; } = default!;

    [Parameter] public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();
    [Parameter] public bool IsProcessing { get; set; }
    [Parameter] public string? Error { get; set; }
    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback<bool> IsVisibleChanged { get; set; }
    [Parameter] public EventCallback OnValidSubmit { get; set; }
    [Parameter] public bool RequiresPasswordChange { get; set; }
    [Parameter] public EventCallback OnTemporaryPasswordChanged { get; set; }

    public List<string> ValidationErrors { get; set; } = new();
    public bool ShowPassword { get; set; } = false;
    public bool ShowSupportDetails { get; set; }
    protected bool IsTemporaryPasswordMode { get; set; }
    protected bool ShowTemporaryPasswordForm => RequiresPasswordChange || IsTemporaryPasswordMode;
    protected string TemporaryNewPassword { get; set; } = string.Empty;
    protected string TemporaryConfirmPassword { get; set; } = string.Empty;
    protected string? TemporaryPasswordError { get; set; }
    protected bool IsTemporaryPasswordChangeProcessing { get; set; }

    protected async Task CompleteTemporaryPasswordChangeAsync()
    {
        TemporaryPasswordError = null;
        if (string.IsNullOrWhiteSpace(MemberLogin.Email) || string.IsNullOrWhiteSpace(MemberLogin.Password))
        {
            TemporaryPasswordError = "Enter the account email and temporary password.";
            return;
        }

        if (!string.Equals(TemporaryNewPassword, TemporaryConfirmPassword, StringComparison.Ordinal))
        {
            TemporaryPasswordError = "The new passwords do not match.";
            return;
        }

        if (!IsStrongPassword(TemporaryNewPassword))
        {
            TemporaryPasswordError = "Use at least 8 characters with uppercase, lowercase, a number, and a symbol.";
            return;
        }

        IsTemporaryPasswordChangeProcessing = true;
        try
        {
            bool completed = await AuthService.CompleteTemporaryPasswordChangeAsync(new CompleteTemporaryPasswordChangeRequest
            {
                Email = MemberLogin.Email,
                TemporaryPassword = MemberLogin.Password.Trim(),
                NewPassword = TemporaryNewPassword,
                ConfirmPassword = TemporaryConfirmPassword
            });

            if (!completed)
            {
                TemporaryPasswordError = AuthService.TemporaryPasswordChangeError
                    ?? "The temporary password is incorrect or expired. Contact an administrator for a new one.";
                return;
            }

            await OnTemporaryPasswordChanged.InvokeAsync();
        }
        catch (HttpRequestException)
        {
            TemporaryPasswordError = "The password could not be changed because the service is unavailable. Try again later.";
        }
        finally
        {
            IsTemporaryPasswordChangeProcessing = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private static bool IsStrongPassword(string password) =>
        password.Length >= 8 && password.Any(char.IsUpper) && password.Any(char.IsLower) &&
        password.Any(char.IsDigit) && password.Any(ch => !char.IsLetterOrDigit(ch));

    protected void ToggleSupportDetails()
    {
        ShowSupportDetails = !ShowSupportDetails;
    }

    protected void UseTemporaryPassword()
    {
        IsTemporaryPasswordMode = true;
        TemporaryPasswordError = null;
    }

    protected void ReturnToSignIn()
    {
        IsTemporaryPasswordMode = false;
        TemporaryPasswordError = null;
        TemporaryNewPassword = string.Empty;
        TemporaryConfirmPassword = string.Empty;
    }

    protected async Task CloseAsync()
    {
        IsVisible = false;
        ValidationErrors.Clear();
        Error = null;

        if (IsVisibleChanged.HasDelegate) await IsVisibleChanged.InvokeAsync(false);

        // ensure Blazor re-renders the modal markup (no direct DOM removal)
        await InvokeAsync(StateHasChanged);
        await Task.Yield();
    }

    protected void TogglePasswordVisibility()
    {
        ShowPassword = !ShowPassword;
    }

    protected async Task HandleSubmitAsync()
    {
        if (ShowTemporaryPasswordForm)
        {
            await CompleteTemporaryPasswordChangeAsync();
            return;
        }

        ValidationErrors.Clear();
        Error = null;

        // Validate using FluentValidation
        var validationResult = await Validator.ValidateAsync(MemberLogin);

        if (!validationResult.IsValid)
        {
            ValidationErrors = [.. validationResult.Errors.Select(e => e.ErrorMessage)];
            return;
        }

        if (OnValidSubmit.HasDelegate)
        {
            await OnValidSubmit.InvokeAsync(null);
        }
    }
}
