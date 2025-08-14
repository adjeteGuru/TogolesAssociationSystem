using FluentValidation;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TogoleseSolidarity.APP;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;
using TogoleseSolidarity.Core.ValidatorServices;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://localhost:7203/") });
builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri("https://localhost:7203/");
}).AddHttpMessageHandler(sp =>
{
    // Ensure a new instance of AuthorizationMessageHandler is created for each request
    return sp.GetRequiredService<AuthorizationMessageHandler>()
        .ConfigureHandler(
            authorizedUrls: new[] { "https://localhost:7203/" },
            scopes: new[] { "https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite" });
});

//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/") });

////Configure a single HttpClient instance with optional authorization
//builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
//{
//    client.BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/");
//}).AddHttpMessageHandler(sp =>
//{
//    // Ensure a new instance of AuthorizationMessageHandler is created for each request
//    return sp.GetRequiredService<AuthorizationMessageHandler>()
//        .ConfigureHandler(
//            authorizedUrls: ["https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/"],
//            scopes: ["https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite"]);
//});

// Register the HttpClient for general use
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

// Register application services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IAlertService, AlertService>();

var validators = new[]
{
    typeof(ClaimValidator),
    typeof(MemberValidator),
    typeof(MembershipContributionValidator)
};

foreach (var validator in validators)
{
    builder.Services.AddValidatorsFromAssemblyContaining(validator);
}

// Configure MSAL authentication
//builder.Services.AddMsalAuthentication(options =>
//{
//    builder.Configuration.Bind("AzureAdB2C", options.ProviderOptions.Authentication);
//    options.ProviderOptions.DefaultAccessTokenScopes.Add("https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite");
//});

builder.Services.AddMsalAuthentication(options =>
{
    options.ProviderOptions.Authentication.Authority = builder.Configuration["AzureAdB2C:Instance"] + builder.Configuration["AzureAdB2C:SignUpSignInPolicyId"];
    options.ProviderOptions.Authentication.ClientId = builder.Configuration["AzureAdB2C:ClientId"];
    options.ProviderOptions.DefaultAccessTokenScopes.Add("https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite");
});

await builder.Build().RunAsync();
