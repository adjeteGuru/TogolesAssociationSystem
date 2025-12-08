using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;

namespace TogoleseSolidarity.APP.Shared;

public class LogoutComponent : ComponentBase
{
    [Inject] IAuthService AuthService { get; set; } = default!;

    public async Task Logout()
    {
        await AuthService.LogoutAsync();
    }
}
