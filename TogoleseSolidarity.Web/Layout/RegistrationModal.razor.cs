using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout;

public class RegistrationModalComponent : ComponentBase
{
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }
    public bool IsBusy { get; set; }
    public string? ErrorMessage { get; set; }

    public MemberRegisterRequestModel RegisterRequest { get; set; } = new MemberRegisterRequestModel
    {
        Email = string.Empty,
        FirstName = string.Empty,
        LastName = string.Empty,
    };

    public Task Show()
    {
        ErrorMessage = null;
        RegisterRequest = new MemberRegisterRequestModel
        {
            Email = string.Empty,
            FirstName = string.Empty,
            LastName = string.Empty,
        };
        IsVisible = true;
        return InvokeAsync(StateHasChanged);
    }

    protected async Task OnCancelClicked()
    {
        IsVisible = false;

        // notify parent (for @bind-IsVisible)
        if (IsVisibleChanged.HasDelegate)
        {
            await IsVisibleChanged.InvokeAsync(false);
        }

        StateHasChanged();
    }

    public Task Close()
    {
        IsVisible = false;
        return InvokeAsync(StateHasChanged);
    }

    // Allow parent to handle form submission
    [Parameter]
    public EventCallback OnValidSubmit { get; set; }

    public async Task HandleSubmitAsync()
    {
        ErrorMessage = null;
        IsBusy = true;

        // Immediately update UI so submit button becomes disabled
        await InvokeAsync(StateHasChanged);

        try
        {
            var hasPassword = !string.IsNullOrWhiteSpace(RegisterRequest.Password);
            var hasPasswordConfirm = !string.IsNullOrWhiteSpace(RegisterRequest.PasswordConfirm);

            // If at least one password field supplied, require both and require match
            if (hasPassword || hasPasswordConfirm)
            {
                if (!hasPassword || !hasPasswordConfirm || RegisterRequest.Password != RegisterRequest.PasswordConfirm)
                {
                    ErrorMessage = "Passwords do not match.";
                    return;
                }
            }

            var payload = new MemberRegisterRequestModel()
            {
                Email = RegisterRequest.Email ?? string.Empty,
                FirstName = RegisterRequest.FirstName ?? string.Empty,
                LastName = RegisterRequest.LastName ?? string.Empty,
                // Only include passwords when the user provided them and they matched
                Password = hasPassword ? RegisterRequest.Password : null,
                PasswordConfirm = hasPasswordConfirm ? RegisterRequest.PasswordConfirm : null,
            };

            var registerSuccess = await AuthService.Register(payload);

            if (!registerSuccess)
            {
                // Keep modal open so user can retry; display message
                ErrorMessage = "Registered but automatic login failed. Please log in manually.";
                return;
            }

            // Provide feedback to the user about successful registration
            ErrorMessage = "Registration successful! Redirecting to login page...";
            await InvokeAsync(StateHasChanged);

            // Wait for a short delay to allow the user to see the message
            await Task.Delay(2000);

            // Close the registration modal
            await Close();

            // Navigate to the login page
            NavigationManager.NavigateTo("/login");

            // Wait for the user to log in
            while (!await AuthService.IsUserAuthenticatedAsync())
            {
                await Task.Delay(500); // Poll every 500ms
            }

            // Pass all registration values (except password) via query string for prefill
            static string qs(string? v) => Uri.EscapeDataString(v ?? string.Empty);

            var qsEmail = qs(RegisterRequest.Email);
            var qsFirst = qs(RegisterRequest.FirstName);
            var qsLast = qs(RegisterRequest.LastName);

            var url = $"/createmember?email={qsEmail}&firstName={qsFirst}&lastName={qsLast}";
            // Navigate to the CreateMember page
            NavigationManager.NavigateTo(url);

            // Notify parent after successful submission (optional)
            if (OnValidSubmit.HasDelegate)
            {
                await OnValidSubmit.InvokeAsync(null);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Registration failed: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            // If user navigated directly to /register, open the modal automatically
            if (NavigationManager.Uri.TrimEnd('/').Contains("/register", StringComparison.OrdinalIgnoreCase))
            {
                await Show();
            }
        }
    }
}