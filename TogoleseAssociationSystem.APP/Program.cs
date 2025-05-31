using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TogoleseSolidarity.APP;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/") });

// Configure a single HttpClient instance with optional authorization
builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/");
}).AddHttpMessageHandler(sp =>
{
    // Ensure a new instance of AuthorizationMessageHandler is created for each request
    return sp.GetRequiredService<AuthorizationMessageHandler>()
        .ConfigureHandler(
            authorizedUrls: new[] { "https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/" },
            scopes: new[] { "https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite" });
});

// Register the HttpClient for general use
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

// Register application services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IAlertService, AlertService>();

// Configure MSAL authentication
builder.Services.AddMsalAuthentication(options =>
{
    builder.Configuration.Bind("AzureAdB2C", options.ProviderOptions.Authentication);
    options.ProviderOptions.DefaultAccessTokenScopes.Add("https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite");
});

await builder.Build().RunAsync();
