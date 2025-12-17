using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using System;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Shared;

public class RegistrationModalComponent : ComponentBase
{
    [Inject] public HttpClient Http { get; set; } = default!;
    [Inject] public TogoleseSolidarity.Core.Auth.IAuthService AuthService { get; set; } = default!;
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;

    public bool Visible { get; set; }
    public bool IsBusy { get; set; }
    public string? ErrorMessage { get; set; }

    public MemberRegisterRequestModel RegisterRequest { get; set; } = new MemberRegisterRequestModel();

    public Task Show()
    {
        ErrorMessage = null;
        RegisterRequest = new MemberRegisterRequestModel();
        Visible = true;
        return InvokeAsync(StateHasChanged);
    }

    // Simple Blazor-only Close (no JS)
    public Task Close()
    {
        Visible = false;
        return InvokeAsync(StateHasChanged);
    }

    public async Task SubmitAsync()
    {
        await HandleRegister();
    }

    public async Task HandleRegister()
    {
        ErrorMessage = null;
        IsBusy = true;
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
                ErrorMessage = "Registered but automatic login failed. Please log in manually.";
                return;
            }

            // Close via Blazor and wait for render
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