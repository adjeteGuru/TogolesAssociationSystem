using AutoMapper;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Logging;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi.Models;
using Serilog;
using Stripe;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json;
using System.Text.Json.Serialization;
using TogoleseSolidarity.API.Middleware;
using TogoleseSolidarity.Application.AutoMapper;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.Factories;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;
using TogoleseSolidarity.Infrastructure.Repositories;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateLogger();


var builder = WebApplication.CreateBuilder(args);

var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
if (environment == Environments.Development)
{
    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Debug()
    .WriteTo.Console());
}
else
{
    //var keyVaultUri = builder.Configuration["KeyVault:VaultUri"];
    //if (string.IsNullOrWhiteSpace(keyVaultUri))
    //{
    //    throw new ArgumentNullException("KeyVault:VaultUri");
    //}

    //var secretClient = new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential());
    //builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());

    //builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    //.MinimumLevel.Debug()
    //.WriteTo.Console()
    //.WriteTo.ApplicationInsights(
    //    new TelemetryConfiguration
    //    {
    //        ConnectionString = builder.Configuration["ApplicationInsightsConnectionString"]
    //    }, TelemetryConverter.Traces));

    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
   .MinimumLevel.Debug()
   .WriteTo.Console());
}

var azureAdConfig = builder.Configuration.GetSection("AzureAd").Get<AzureAdSettings>();
var azureAdB2CConfig = builder.Configuration.GetSection("AzureAdB2C").Get<AzureAdB2cSettings>();
var swaggerConfig = builder.Configuration.GetSection("SwaggerConfiguration").Get<SwaggerSettings>();
var stripeConfig = builder.Configuration.GetSection("Stripe").Get<StripeSettings>();

//if (stripeConfig != null && !string.IsNullOrEmpty(stripeConfig.SecretKey))
//{
//    StripeConfiguration.ApiKey = stripeConfig.SecretKey;
//}

builder.Services.AddControllers(options =>
    {
    options.ReturnHttpNotAcceptable = true;
}).AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
      options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        //if (azureAdB2CConfig == null)
        //{
        //    throw new InvalidOperationException("AzureAdB2C configuration section is missing or invalid.");
        //}
        options.Authority = azureAdB2CConfig.Authority;
        options.Audience = azureAdB2CConfig.ClientId;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = new[]
            {
                // policies issuers
                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.SignUpSignInPolicyId}/v2.0/",
                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.ResetPasswordPolicyId}/v2.0/",
                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.EditProfilePolicyId}/v2.0/",
                $"https://togolesesolidarity.b2clogin.com/{azureAdB2CConfig.TenantId}/v2.0/"
            },
            ValidateAudience = true,
            ValidAudience = azureAdB2CConfig.ClientId,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true
        };
    });

builder.Services.AddScoped<IAuthorizationHandler, PrivilegeHandler>();
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.AddScoped<IMailFactory, MailFactory>();
//builder.Services.Configure<AzureAdB2cSettings>(builder.Configuration.GetSection("AzureAdB2C"));
builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection("Stripe"));
builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();

#if DEBUG
builder.Services.AddScoped<IMailService, LocalMailService>();
#else
builder.Services.AddScoped<IMailService, CloudMailService>();
#endif

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminPrivilege", policy =>
    {   //this if Authorization API Service is used to get permission from the roles assigned to the user
        //policy.AddRequirements(new PrivilegeRequirement { Role = "admin", ApplicationId = 1 });
        policy.Requirements.Add(new PrivilegeRequirement());
    });
});

//builder.Services.AddApiVersioning(setupAction =>
//{
//    setupAction.ReportApiVersions = true;
//    setupAction.AssumeDefaultVersionWhenUnspecified = true;
//    setupAction.DefaultApiVersion = new ApiVersion(1, 0);
//}).AddMvc();

//builder.Services.AddSwaggerGen(o =>
//{
//    o.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
//    {
//        Type = SecuritySchemeType.OAuth2,
//        Flows = new OpenApiOAuthFlows
//        {
//            AuthorizationCode = new OpenApiOAuthFlow
//            {
//                AuthorizationUrl = new Uri("https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/b2c_1_signup_signin_policy/oauth2/v2.0/authorize"),
//                TokenUrl = new Uri("https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/b2c_1_signup_signin_policy/oauth2/v2.0/token"),
//                Scopes = new Dictionary<string, string>
//                {
//                    {"Local Access Togolese Solidarity API", "User.ReadWrite"},
//                    {"Access Togolese Solidarity API", "https://togolesesolidarity.onmicrosoft.com/Togolese-Solidarity-API/User.ReadWrite"}
//                }
//            }
//        }
//        //Flows = new OpenApiOAuthFlows
//        //{
//        //    Implicit = new OpenApiOAuthFlow
//        //    {
//        //        AuthorizationUrl = new Uri(string.Format(swaggerConfig.AuthUrlFormat, azureAdConfig.TenantId), UriKind.RelativeOrAbsolute),
//        //        Scopes = new Dictionary<string, string>
//        //        {
//        //            {swaggerConfig.Scope, swaggerConfig.AuthScope}
//        //        }
//        //    }

//    });
//    o.AddSecurityRequirement(new OpenApiSecurityRequirement
//    {
//        {
//            new OpenApiSecurityScheme
//            {
//                Reference = new OpenApiReference
//                {
//                    Id = "oauth2",
//                    Type = ReferenceType.SecurityScheme
//                }
//            }, new List<string>()
//        }
//    });
//    o.SwaggerDoc(swaggerConfig.Version, new OpenApiInfo
//    {
//        Title = swaggerConfig.Title,
//        Version = swaggerConfig.Version
//    });
//    o.DescribeAllParametersInCamelCase();

//    AddSwaggerXmlComments(o);
//});

//Adding OIDC authentication
//builder.Services.AddAuthentication(options => 
//{ 
//    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
//options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme; }
//).AddOpenIdConnect(options =>
//{
//    options.ClientId = azureAdB2CConfig.ClientId;
//    options.ClientSecret = "your-client-secret";
//    options.Authority = "https://your-identity-provider.com";
//    options.ResponseType = OpenIdConnectResponseType.Code;
//    options.CallbackPath = "/signin-oidc";
//    options.Scope.Add("openid");
//    options.Scope.Add("profile");
//    options.Scope.Add("email");
//});

//builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
//    .AddSignIn("AzureAdB2C", builder.Configuration,
//    options => Configuration.Bind("AzureAdB2C", options));

//builder.Services.Configure<OpenIdConnectOptions>(builder.Configuration.GetSection("AzureAdB2C"));
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();

#if DEBUG
//Registering this DbContext connection string for local development
builder.Services.AddDbContext<AppDbContext>(options =>
{
    //consider using secrets uri from appsettings.json linked to keyvault to fetch the connection string
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnectionString"));
});
#else
//Registering this DbContext connection string for production environment
builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("WebConnectionString"));
});
#endif

var mapperConfig = new MapperConfiguration(mc =>
{
    mc.AddProfile(new Profiles());
});

static B2CMetadata GetB2CMetadata(AzureAdB2cSettings adB2CSettings)
{
    using var client = new HttpClient { BaseAddress = new Uri(adB2CSettings.SignInMetadataAddress) };
    using var request = new HttpRequestMessage(HttpMethod.Get, string.Empty);
    using var response = client.Send(request);

    response.EnsureSuccessStatusCode();

    using var content = response.Content.ReadAsStream();
    var resultDeserialized = JsonSerializer.Deserialize<B2CMetadata>(content);

    return new B2CMetadata
    {
        TokenEndpoint = resultDeserialized!.TokenEndpoint ?? throw new ArgumentNullException(resultDeserialized.TokenEndpoint),
        Issuer = resultDeserialized.Issuer ?? throw new ArgumentNullException(resultDeserialized.Issuer)
    };
}

static void AddSwaggerXmlComments(SwaggerGenOptions options)
{
    foreach (var xmlDocFile in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.XML"))
        options.IncludeXmlComments(xmlDocFile);
}
builder.Services.AddMemoryCache();
IMapper mapper = mapperConfig.CreateMapper();
builder.Services.AddSingleton(mapper);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseCors(
    policy => policy
    .WithOrigins("https://red-water-08711f00f.6.azurestaticapps.net", "https://localhost:7031")
    .AllowAnyMethod()
    .WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization)
    .AllowCredentials());

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.Run();

public partial class Program { }
