using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.DTOs;
using Blazored.LocalStorage;

namespace TogoleseSolidarity.APP.Pages;

public class LoginComponent : ComponentBase
{
    // Initialize to avoid null reference
    public MemberLoginRequest LoginRequest { get; set; } = new MemberLoginRequest();

    [Inject] public AuthService AuthService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] public CustomAuthStateProvider CustomAuthStateProvider { get; set; } = default!;
    [Inject] public ILocalStorageService LocalStorageService { get; set; } = default!;

    //protected override void OnInitialized()
    //{
    //    //LoginRequest = new MemberLoginRequest { Email = string.Empty, Password = string.Empty};
    //}
    public async Task HandleLogin()
    {
        var success = await AuthService.Login(LoginRequest);
        if (success)
        {
            // Notify Blazor auth system
            var token = await LocalStorageService.GetItemAsync<string>("accessToken");
            CustomAuthStateProvider.NotifyUserAuthentication(token);

            NavigationManager.NavigateTo("/");
        }
    }
}
