using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using TogoleseSolidarity.APP;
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
//builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
//{
//    client.BaseAddress = new Uri(apiBaseAddress);
//})
//.AddHttpMessageHandler<BrowserCredentialsHandler>()
//.AddHttpMessageHandler<AuthMessageHandler>();

//builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
}).AddHttpMessageHandler(sp =>
        sp.GetRequiredService<AuthorizationMessageHandler>().ConfigureHandler(
            authorizedUrls: new[] { apiBaseAddress }
        ));
// Default HttpClient to be injected into services is the authed API client (with AuthMessageHandler)
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthedAPI"));

// Register IAuthService explicitly to use the auth-only client (prevents circular refresh)
//builder.Services.AddScoped<IAuthService>(sp =>
//{
//    var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthAPI");
//    return new TogoleseSolidarity.Core.Auth.AuthService(http,
//        sp.GetRequiredService<ITokenStore>(),
//        sp.GetRequiredService<TogoleseSolidarity.Core.Auth.CustomAuthStateProvider>(),
//        sp.GetRequiredService<NavigationManager>());
//});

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
