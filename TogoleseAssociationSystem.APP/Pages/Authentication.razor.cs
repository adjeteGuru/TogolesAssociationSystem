using Microsoft.AspNetCore.Components;

namespace TogoleseSolidarity.APP.Pages;

public class AuthenticationComponent : ComponentBase
{
    [Parameter]
    public string? Action { get; set; }
}

