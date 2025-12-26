using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout;

public class RegistrationModalComponent : ComponentBase
{
    [Inject] public HttpClient Http { get; set; } = default!;
    [Inject] public IAuthService AuthService { get; set; } = default!;
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;

    [Parameter]
    public bool IsVisible { get; set; }
    // support two-way bind for IsVisible
    [Parameter]
    public EventCallback<bool> IsVisibleChanged { get; set; }
    public bool IsBusy { get; set; }
    public string? ErrorMessage { get; set; }

    public MemberRegisterRequestModel RegisterRequest { get; set; } = new MemberRegisterRequestModel();

    public Task Show()
    {
        ErrorMessage = null;
        RegisterRequest = new MemberRegisterRequestModel();
        IsVisible = true;
        return InvokeAsync(StateHasChanged);
    }

    protected async Task Close(MouseEventArgs args)
    {
        // update child state
        IsVisible = false;

        // notify parent (for @bind-IsVisible)
        if (IsVisibleChanged.HasDelegate)
        {
            await IsVisibleChanged.InvokeAsync(false);
        }

        StateHasChanged();
    }

    // Simple Blazor-only Close (no JS)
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
            var payload = new MemberRegisterRequestModel()
            {
                Email = RegisterRequest.Email ?? string.Empty,
                Password = RegisterRequest.Password ?? string.Empty,
                FirstName = RegisterRequest.FirstName ?? string.Empty,
                LastName = RegisterRequest.LastName ?? string.Empty,
                Telephone = RegisterRequest.Telephone ?? string.Empty,
                Address = RegisterRequest.Address ?? string.Empty,
                City = RegisterRequest.City ?? string.Empty,
                Postcode = RegisterRequest.Postcode ?? string.Empty
            };

            var registerSuccess = await AuthService.Register(payload);

            if (!registerSuccess)
            {
                // Keep modal open so user can retry; display message
                ErrorMessage = "Registered but automatic login failed. Please log in manually.";
                return;
            }

            // Close via Blazor and wait for render (close only after successful endpoint call)
            await Close();

            // small yield to allow auth-state propagation / render
            await Task.Yield();

            // Pass all registration values (except password) via query string for prefill
            string qs(string? v) => Uri.EscapeDataString(v ?? string.Empty);

            var qsEmail = qs(RegisterRequest.Email);
            var qsFirst = qs(RegisterRequest.FirstName);
            var qsLast = qs(RegisterRequest.LastName);
            var qsPhone = qs(RegisterRequest.Telephone);
            var qsAddress = qs(RegisterRequest.Address);
            var qsCity = qs(RegisterRequest.City);
            var qsPostcode = qs(RegisterRequest.Postcode);

            var url = $"/createmember?email={qsEmail}&firstName={qsFirst}&lastName={qsLast}&telephone={qsPhone}&address={qsAddress}&city={qsCity}&postcode={qsPostcode}";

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
            if (NavigationManager.Uri.TrimEnd('/').EndsWith("/register", StringComparison.OrdinalIgnoreCase))
            {
                await Show();
            }
        }
    }
}