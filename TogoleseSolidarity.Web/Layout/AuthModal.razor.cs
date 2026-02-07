using FluentValidation;
using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout;

public class AuthModalComponent : ComponentBase
{
    [Inject] public IValidator<MemberLoginRequest> Validator { get; set; } = default!;

    [Parameter] public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();
    [Parameter] public bool IsProcessing { get; set; }
    [Parameter] public string? Error { get; set; }
    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback<bool> IsVisibleChanged { get; set; }
    [Parameter] public EventCallback OnValidSubmit { get; set; }

    public List<string> ValidationErrors { get; set; } = new();
    public bool ShowPassword { get; set; } = false;

    protected ResetPasswordModalComponent? _resetModal;

    protected async Task ShowResetPassword()
    {
        // close login modal via Blazor state (no JS)
        await CloseAsync();

        // let renderer update DOM so reset modal can be shown reliably
        await Task.Yield();

        if (_resetModal != null)
        {
            await _resetModal.ShowAsync(MemberLogin?.Email ?? string.Empty);
        }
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
