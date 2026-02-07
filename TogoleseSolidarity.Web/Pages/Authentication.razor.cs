using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Pages;

public class AuthenticationComponent : ComponentBase
{
    [Inject] public NavigationManager Navigation { get; set; } = default!;
    [Inject] public IAuthService AuthService { get; set; } = default!;

    [Parameter]
    public string? Action { get; set; }

    // bind target for the modal visibility
    public bool IsModalVisible { get; set; } = true;

    public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();

    protected bool IsProcessing;
    protected string? Error;

    protected override async Task OnParametersSetAsync()
    {
        // ensure modal opens when route indicates login; query changes also re-run this
        if (string.Equals(Action, "login", StringComparison.OrdinalIgnoreCase))
        {
            IsModalVisible = true;
        }

        if (string.Equals(Action, "logout", StringComparison.OrdinalIgnoreCase))
        {
            IsProcessing = true;
            await AuthService.LogoutAsync();
            IsProcessing = false;
            Navigation.NavigateTo("/");
        }
    }

    protected async Task HandleValidSubmit()
    {
        Error = null;
        IsProcessing = true;

        var ok = await AuthService.Login(MemberLogin);
        IsProcessing = false;

        if (ok)
        {
            Navigation.NavigateTo("/createmember");
        }
        else
        {
            Error = "Oops! something wrong happened, please try again.";
            IsModalVisible = true; // keep modal open so user sees the error
        }
    }
}

