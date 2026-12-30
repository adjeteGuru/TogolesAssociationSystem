using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net;
using System.Text.Json;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Core.Validations;
using TogoleseSolidarity.Web;
using TogoleseSolidarity.Web.Configuration;

WebAssemblyHostBuilder builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// This same-origin file is public browser configuration, NOT a place for secrets.
// Replace it in the served wwwroot after publishing to change the API without rebuilding.
using HttpClient configurationClient = new() { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) };
CommunitySettings community = CommunitySettings.Load(builder.Configuration, builder.HostEnvironment.IsDevelopment());
community = await ApiEndpointConfiguration.ApplyCommunityAsync(configurationClient, community, builder.HostEnvironment.IsDevelopment());
builder.Services.AddSingleton(community);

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
    client.BaseAddress = community.ApiBaseAddress;
})
.AddHttpMessageHandler<BrowserCredentialsHandler>();

builder.Services.AddHttpClient("TogoleseSolidarity.AuthedAPI", client =>
{
    client.BaseAddress = community.ApiBaseAddress;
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

namespace TogoleseSolidarity.Web
{
    public static class ApiEndpointConfiguration
    {
        private const string DevelopmentDefault = "https://localhost:7203/";
        private const string ProductionDefault = "https://togosolidarityapi-htbhg6ahehb8a5h7.centralindia-01.azurewebsites.net/";

        public static async Task<CommunitySettings> ApplyCommunityAsync(HttpClient client, CommunitySettings community,
            bool isDevelopment, CancellationToken cancellationToken = default)
        {
            Uri apiAddress = await LoadAsync(client, isDevelopment, cancellationToken, community.ApiBaseAddress);
            if (!community.UseTogoContent && apiAddress != community.ApiBaseAddress)
                throw new InvalidOperationException("For a custom community, ApiBaseUrl must match its configured API address.");
            return community with { ApiBaseAddress = apiAddress };
        }

        public static async Task<Uri> LoadAsync(HttpClient client, bool isDevelopment, CancellationToken cancellationToken = default,
            Uri? fallback = null)
        {
            using HttpRequestMessage request = new(HttpMethod.Get, "api-config.json");
            // Avoid serving a previous deployment's URL from the browser HTTP cache.
            request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Resolve(null, isDevelopment, fallback);
            }

            response.EnsureSuccessStatusCode();
            using Stream content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using JsonDocument document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Public API configuration must be a JSON object.");
            }

            string? configuredUrl = null;
            if (document.RootElement.TryGetProperty("ApiBaseUrl", out JsonElement value) && value.ValueKind != JsonValueKind.Null)
            {
                if (value.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidOperationException("ApiBaseUrl must be a string or null.");
                }
                configuredUrl = value.GetString();
            }

            return Resolve(configuredUrl, isDevelopment, fallback);
        }

        public static Uri Resolve(string? configuredUrl, bool isDevelopment, Uri? fallback = null)
        {
            if (configuredUrl is null && fallback is not null)
                return fallback;
            string url = configuredUrl ?? (isDevelopment ? DevelopmentDefault : ProductionDefault);
            if (string.IsNullOrWhiteSpace(url) ||
                !Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && (uri.Scheme != Uri.UriSchemeHttp || !isDevelopment)) ||
                !string.IsNullOrEmpty(uri.UserInfo) || !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment) || uri.AbsolutePath != "/")
            {
                throw new InvalidOperationException("ApiBaseUrl must be an absolute HTTPS origin without credentials, path, query, or fragment (HTTP is allowed only in development).");
            }

            return uri;
        }
    }
}