using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using TogoleseSolidarity.APP;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.ServiceProvider;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

//#if DEBUG
////Register these for development environment
//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://localhost:7203/") });
//builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
//{
//    client.BaseAddress = new Uri("https://localhost:7203/");
//}).AddHttpMessageHandler(sp =>
//{
//    return sp.GetRequiredService<AuthorizationMessageHandler>()
//        .ConfigureHandler(
//            authorizedUrls: new[] { "https://localhost:7203/" },
//            scopes: new[] { "https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite" });
//});
//#else
////Register these for production environment
//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/") });
//builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
//{
//    client.BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/");
//}).AddHttpMessageHandler(sp =>
//{
//    return sp.GetRequiredService<AuthorizationMessageHandler>()
//        .ConfigureHandler(
//            authorizedUrls: ["https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/"],
//            scopes: ["https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite"]);
//});
//#endif

//use this
//Register these for production environment
builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/") });
builder.Services.AddHttpClient("TogoleseSolidarity.API", client =>
{
    client.BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/");
}).AddHttpMessageHandler(sp =>
{
    return sp.GetRequiredService<AuthorizationMessageHandler>()
        .ConfigureHandler(
            authorizedUrls: ["https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net/"],
            scopes: ["https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite"]);
});

//this for production only - deduplicate identical requests
builder.Services.AddTransient<DedupHttpMessageHandler>();
builder.Services.AddHttpClient("TogoleseSolidarity.API", client => client.BaseAddress = new Uri("https://togolesesolidarityapi-dxanh3ckcwfxfeds.canadacentral-01.azurewebsites.net"))
       .AddHttpMessageHandler<DedupHttpMessageHandler>();


////this for local testing only - deduplicate identical requests
//builder.Services.AddTransient<DedupHttpMessageHandler>();
//     builder.Services.AddHttpClient("TogoleseSolidarity.API", client => client.BaseAddress = new Uri("https://localhost:7203/"))
//            .AddHttpMessageHandler<DedupHttpMessageHandler>();

// Register the HttpClient for general use
builder.Services.AddScoped(sp => sp.GetRequiredService<IHttpClientFactory>().CreateClient("TogoleseSolidarity.API"));

// Register application services
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IAlertService, AlertService>();

builder.Services.AddScoped<AdminState>();

builder.Services.AddMsalAuthentication(options =>
{
    options.ProviderOptions.Authentication.Authority = builder.Configuration["AzureAdB2C:Instance"] + builder.Configuration["AzureAdB2C:SignUpSignInPolicyId"];
    options.ProviderOptions.Authentication.ClientId = builder.Configuration["AzureAdB2C:ClientId"];
    options.ProviderOptions.DefaultAccessTokenScopes.Add("https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite");
});

await builder.Build().RunAsync();
