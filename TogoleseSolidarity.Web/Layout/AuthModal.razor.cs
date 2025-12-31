using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Layout;

public class AuthModalComponent : ComponentBase
{
    [Parameter] public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();
    [Parameter] public bool IsProcessing { get; set; }
    [Parameter] public string? Error { get; set; }
    [Parameter] public bool IsVisible { get; set; }
    [Parameter] public EventCallback<bool> IsVisibleChanged { get; set; }
    [Parameter] public EventCallback OnValidSubmit { get; set; }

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
        if (IsVisibleChanged.HasDelegate) await IsVisibleChanged.InvokeAsync(false);

        // ensure Blazor re-renders the modal markup (no direct DOM removal)
        await InvokeAsync(StateHasChanged);
        await Task.Yield();
    }

    protected async Task HandleSubmitAsync()
    {
        if (OnValidSubmit.HasDelegate)
        {
            await OnValidSubmit.InvokeAsync(null);
        }
    }
}
