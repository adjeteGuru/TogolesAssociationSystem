using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout;

public class RegistrationModalComponent : ComponentBase
{
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] public IValidator<MemberRegisterRequestModel> Validator { get; set; } = default!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = default!;

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }
    public bool IsBusy { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> ValidationErrors { get; set; } = [];
    
    // Password visibility toggles
    public bool ShowPassword { get; set; } = false;
    public bool ShowConfirmPassword { get; set; } = false;
    public int PasswordStrength { get; set; } = 0;

    public MemberRegisterRequestModel RegisterRequest { get; set; } = new MemberRegisterRequestModel
    {
        Email = string.Empty,
        FirstName = string.Empty,
        LastName = string.Empty,
        Telephone = string.Empty,
    };

    public Task Show()
    {
        ErrorMessage = null;
        ValidationErrors.Clear();
        ShowPassword = false;
        ShowConfirmPassword = false;
        PasswordStrength = 0;
        RegisterRequest = new MemberRegisterRequestModel
        {
            Email = string.Empty,
            FirstName = string.Empty,
            LastName = string.Empty,
            Telephone = string.Empty,   
        };
        IsVisible = true;
        return InvokeAsync(StateHasChanged);
    }
    
    protected async Task OnCancelClicked()
    {
        IsVisible = false;
        await JSRuntime.InvokeVoidAsync("blazorHelpers.setRegistrationModalScrollLock", false);

        // notify parent (for @bind-IsVisible)
        if (IsVisibleChanged.HasDelegate)
        {
            await IsVisibleChanged.InvokeAsync(false);
        }

        StateHasChanged();
    }

    public async Task Close()
    {
        IsVisible = false;
        await JSRuntime.InvokeVoidAsync("blazorHelpers.setRegistrationModalScrollLock", false);
        await InvokeAsync(StateHasChanged);
    }

    // Allow parent to handle form submission
    [Parameter]
    public EventCallback OnValidSubmit { get; set; }

    public async Task HandleSubmitAsync()
    {
        ErrorMessage = null;
        ValidationErrors.Clear();
        IsBusy = true;

        // Immediately update UI so submit button becomes disabled
        await InvokeAsync(StateHasChanged);

        try
        {
            // Validate the registration request using FluentValidation
            ValidationResult validationResult = await Validator.ValidateAsync(RegisterRequest);

            if (!validationResult.IsValid)
            {
                ValidationErrors = validationResult.Errors
                    .Select(e => e.ErrorMessage)
                    .ToList();
                ErrorMessage = "Please correct the validation errors below.";
                return;
            }

            bool hasPassword = !string.IsNullOrWhiteSpace(RegisterRequest.Password);
            bool hasPasswordConfirm = !string.IsNullOrWhiteSpace(RegisterRequest.PasswordConfirm);

            // If at least one password field supplied, require both and require match
            if (hasPassword || hasPasswordConfirm)
            {
                if (!hasPassword || !hasPasswordConfirm || RegisterRequest.Password != RegisterRequest.PasswordConfirm)
                {
                    ErrorMessage = "Passwords do not match.";
                    ValidationErrors.Add("Passwords must match.");
                    return;
                }
            }

            MemberRegisterRequestModel payload = new MemberRegisterRequestModel()
            {
                Email = RegisterRequest.Email ?? string.Empty,
                FirstName = RegisterRequest.FirstName ?? string.Empty,
                LastName = RegisterRequest.LastName ?? string.Empty,
                Telephone = RegisterRequest.Telephone ?? string.Empty,
                // Only include passwords when the user provided them and they matched
                Password = hasPassword ? RegisterRequest.Password : null,
                PasswordConfirm = hasPasswordConfirm ? RegisterRequest.PasswordConfirm : null,
            };

            bool registerSuccess = await AuthService.Register(payload);

            if (!registerSuccess)
            {
                // Keep modal open so user can retry; display message
                ErrorMessage = "Registration could not be completed. Please check your details and try again.";
                return;
            }

            // Sign the new member in immediately so the profile completion page can use
            // the normal authenticated member flow.
            bool loginSuccess;
            try
            {
                loginSuccess = await AuthService.Login(new MemberLoginRequest
                {
                    Email = payload.Email,
                    Password = payload.Password ?? string.Empty
                });
            }
            catch (HttpRequestException)
            {
                loginSuccess = false;
            }

            if (!loginSuccess)
            {
                ErrorMessage = "Your account was created, but automatic sign-in failed. Please sign in with your new email and password to complete your profile.";
                await InvokeAsync(StateHasChanged);
                return;
            }

            ErrorMessage = "Registration successful! Continue by completing your member profile.";
            await InvokeAsync(StateHasChanged);

            // Pass the non-secret registration values so the profile form is prefilled.
            static string qs(string? v) => Uri.EscapeDataString(v ?? string.Empty);

            string qsEmail = qs(payload.Email);
            string qsFirst = qs(payload.FirstName);
            string qsLast = qs(payload.LastName);
            string qsTelephone = qs(payload.Telephone);

            string url = $"/createmember?email={qsEmail}&firstName={qsFirst}&lastName={qsLast}&telephone={qsTelephone}";

            if (OnValidSubmit.HasDelegate)
            {
                await OnValidSubmit.InvokeAsync(null);
            }

            await Close();
            NavigationManager.NavigateTo(url);
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Registration failed: {ex.Message}";
            ValidationErrors.Add(ex.Message);
        }
        finally
        {
            IsBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected void TogglePasswordVisibility()
    {
        ShowPassword = !ShowPassword;
    }

    protected void ToggleConfirmPasswordVisibility()
    {
        ShowConfirmPassword = !ShowConfirmPassword;
    }

    protected void OnPasswordInput(ChangeEventArgs e)
    {
        string password = e.Value?.ToString() ?? string.Empty;
        RegisterRequest.Password = password;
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
            _ => ""
        };
    }

    protected string GetPasswordStrengthTextClass()
    {
        return PasswordStrength switch
        {
            1 => "text-danger",
            2 => "text-warning",
            3 => "text-info",
            4 => "text-primary",
            5 => "text-success",
            _ => "text-muted"
        };
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Locking is handled by OnParametersSetAsync using modalHelpers.
    }

    protected override async Task OnParametersSetAsync()
    {
        await base.OnParametersSetAsync();

        // Lock or restore document scrolling based on modal visibility
        await JSRuntime.InvokeVoidAsync("blazorHelpers.setRegistrationModalScrollLock", IsVisible);
    }
}