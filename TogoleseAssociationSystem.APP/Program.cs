// PSEUDOCODE / PLAN:
// 1. Rename the "plain" auth HttpClient registration from "TogoleseSolidarity.PlainAPI" to "TogoleseSolidarity.AuthAPI"
//    - This client is used by AuthService and must NOT have the AuthMessageHandler attached.
//    - Keep BrowserCredentialsHandler so cookies are included.
// 2. Rename the main API client registration from "TogoleseSolidarity.API" to "TogoleseSolidarity.AuthedAPI"
//    - This client will continue to attach AuthMessageHandler so application services get automatic token handling.
// 3. Update the default HttpClient injection so it resolves the authed client.
// 4. Update the explicit IAuthService factory to request the new auth client name.
// 5. Add concise comments near registrations explaining the intent to avoid circular refresh issues.
// 6. Do not change other DI registrations or runtime behavior.
// 7. Keep BrowserCredentialsHandler implementation intact.

// NOTE: If other project files reference the old client names, update those references accordingly.

using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.Extensions.DependencyInjection;
using TogoleseSolidarity.APP;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseAddress = builder.HostEnvironment.IsDevelopment()
    ? "https://localhost:7203/"
    : "https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/";


// Browser credentials handler (for cookies)
builder.Services.AddTransient<BrowserCredentialsHandler>();

// Register TokenStore and AuthStateProvider (single implementation)
builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<TogoleseSolidarity.Core.Auth.CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<TogoleseSolidarity.Core.Auth.CustomAuthStateProvider>());

// -----------------------------------------------------------------------------
// HttpClient registrations (renamed for clarity)
// - "TogoleseSolidarity.AuthAPI" : plain client used only by AuthService (no AuthMessageHandler)
// - "TogoleseSolidarity.AuthedAPI" : client used by app services (has AuthMessageHandler)
// -----------------------------------------------------------------------------

// Auth client used for login/refresh/logout endpoints.
// Important: must NOT include AuthMessageHandler to avoid circular refresh calls.
// It still includes BrowserCredentialsHandler so cookies are sent with requests.
builder.Services.AddHttpClient("TogoleseSolidarity.AuthAPI", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
})
.AddHttpMessageHandler<BrowserCredentialsHandler>();

// Register AuthMessageHandler after TokenStore & CustomAuthStateProvider are registered
builder.Services.AddTransient<AuthMessageHandler>();

// API client used by most services — attaches AuthMessageHandler so tokens are added and 401->refresh logic runs.
builder.Services.AddHttpClient("TogoleseSolidarity.AuthedAPI", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
})
.AddHttpMessageHandler<BrowserCredentialsHandler>()
.AddHttpMessageHandler<AuthMessageHandler>();

// Default HttpClient to be injected into services is the authed API client (with AuthMessageHandler)
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthedAPI"));

// Register IAuthService explicitly to use the auth-only client (prevents circular refresh)
builder.Services.AddScoped<IAuthService>(sp =>
{
    var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthAPI");
    return new AuthService(http,
        sp.GetRequiredService<ITokenStore>(),
        sp.GetRequiredService<TogoleseSolidarity.Core.Auth.CustomAuthStateProvider>(),
        sp.GetRequiredService<NavigationManager>());
});

// App services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAlertService, AlertService>();

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AdminState>();

var host = builder.Build();

// Non-blocking bootstrap refresh
_ = Task.Run(async () =>
{
    try
    {
        using var scope = host.Services.CreateScope();
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        await auth.TryBootstrapAsync();
    }
    catch { }
});

await host.RunAsync();

internal class BrowserCredentialsHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}
