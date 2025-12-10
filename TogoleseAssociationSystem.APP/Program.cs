using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TogoleseSolidarity.APP;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.Auth;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// Centralize API config
var apiBaseAddress = builder.HostEnvironment.IsDevelopment()
    ? "https://localhost:7203/"
    : "https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/";

var apiScopes = new[] { "https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite" };

// Optional: register dedup only in development
//if (builder.HostEnvironment.IsDevelopment())
//{
//    builder.Services.AddTransient<DedupHttpMessageHandler>();
//}

//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://localhost:7031") });
// Register HttpClient if AuthService depends on it
//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(apiBaseAddress) });

// Register named HttpClient for the API with the AuthorizationMessageHandler using CUSTOM AuthMessageHandler
builder.Services.AddScoped<AuthMessageHandler>();

builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
});


// Provide a typed client: the default HttpClient via the factory so components that inject HttpClient get the named API client
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IAuthService, AuthService>();

//// If you registered DedupHttpMessageHandler above and want it in the pipeline in development:
//#if DEBUG
//    .AddHttpMessageHandler<DedupHttpMessageHandler>()
//#endif
//    .AddHttpMessageHandler(sp =>
//        sp.GetRequiredService<AuthorizationMessageHandler>().ConfigureHandler(
//            authorizedUrls: new[] { apiBaseAddress },
//            scopes: apiScopes
//        ));

//builder.Services.AddMsalAuthentication(options =>
//{
//    builder.Configuration.Bind("AzureAd", options.ProviderOptions.Authentication);
//    options.ProviderOptions.DefaultAccessTokenScopes.Add("api://dc95599a-a333-4de8-85d2-6ecc728095d5/Admin.Read");
//});


// Register application services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAlertService, AlertService>();
builder.Services.AddScoped<ITokenStore, TokenStore>();

builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AdminState>();
builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());

var host = builder.Build();

await host.RunAsync();

