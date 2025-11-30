using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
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

// Register named HttpClient for the API with the AuthorizationMessageHandler
builder.Services.AddTransient<CustomAuthorizationMessageHandler>();
builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri(apiBaseAddress);
}).AddHttpMessageHandler<CustomAuthorizationMessageHandler>();

//// If you registered DedupHttpMessageHandler above and want it in the pipeline in development:
//#if DEBUG
//    .AddHttpMessageHandler<DedupHttpMessageHandler>()
//#endif
//    .AddHttpMessageHandler(sp =>
//        sp.GetRequiredService<AuthorizationMessageHandler>().ConfigureHandler(
//            authorizedUrls: new[] { apiBaseAddress },
//            scopes: apiScopes
//        ));

// Provide the default HttpClient via the factory so components that inject HttpClient get the named API client
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

// Register application services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAlertService, AlertService>();

builder.Services.AddScoped<AdminState>();

// Add this line before builder.Build()
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthStateProvider>();
builder.Services.AddAuthorizationCore();

await builder.Build().RunAsync();
