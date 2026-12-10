using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Core.Validations;
using TogoleseSolidarity.Web;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Configure API base URL based on environment
// Development: Local API (run both API and Blazor locally)
// Production: Azure API
string apiBaseAddress = builder.HostEnvironment.IsDevelopment()
    ? "https://localhost:7203/"  // Local API port
    : "https://togosolidarityapi-htbhg6ahehb8a5h7.centralindia-01.azurewebsites.net/";

// Core authorization pieces
builder.Services.AddOptions();
//builder.Services.AddAuthorizationCore();
builder.Services.AddAuthorizationCore(options =>
{
    options.AddPolicy("AdminPrivilege", policy =>
        policy.Requirements.Add(new PrivilegeRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, PrivilegeHandler>();

// Handlers / token store / auth state
builder.Services.AddTransient<BrowserCredentialsHandler>();
builder.Services.AddScoped<ITokenStore, TokenStore>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());
//builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<MemberRegisterRequestValidator>();


// Auth message handler that performs refresh + attaches bearer
builder.Services.AddTransient<AuthMessageHandler>();

// HttpClients:
//  - "AuthAPI" is the plain client used by AuthService for login/refresh/logout (includes browser credentials so cookies flow)
//  - "AuthedAPI" is the app client used by services; it attaches AuthMessageHandler to add Bearer + refresh logic
builder.Services.AddHttpClient("TogoleseSolidarity.AuthAPI", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
})
.AddHttpMessageHandler<BrowserCredentialsHandler>();

builder.Services.AddHttpClient("TogoleseSolidarity.AuthedAPI", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
})
.AddHttpMessageHandler<BrowserCredentialsHandler>()
.AddHttpMessageHandler<AuthMessageHandler>();

// Default HttpClient injected into services will be the authed API
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthedAPI"));

// Replace the IAuthService registration to include the required IRegistrationTokenStore parameter
builder.Services.AddScoped<IAuthService>(sp =>
{
    HttpClient http = sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.AuthAPI");
    return new AuthService(
        http,
        sp.GetRequiredService<ITokenStore>(),
        sp.GetRequiredService<CustomAuthStateProvider>(),
        sp.GetRequiredService<IRegistrationTokenStore>() // <-- Add this argument
    );
});

// App services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<IRegistrationTokenStore, RegistrationTokenStore>();
builder.Services.AddSingleton<ITokenRefreshCoordinator, TokenRefreshCoordinator>();
builder.Services.AddScoped<IAuthBootstrapper, AuthBootstrapper>();

WebAssemblyHost host = builder.Build();

// Attempt bootstrap refresh at startup so AuthenticationStateProvider has token before components render
//IAuthService authService = host.Services.GetRequiredService<IAuthService>();
////await authService.TryBootstrapAsync();

await host.RunAsync();

internal class BrowserCredentialsHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        return base.SendAsync(request, cancellationToken);
    }
}