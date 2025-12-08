using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using AutoMapper;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.ApplicationInsights.Extensibility;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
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
using TogoleseSolidarity.Domain.Entities;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;
using TogoleseSolidarity.Infrastructure.Repositories;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateLogger();


var builder = WebApplication.CreateBuilder(args);
//builder.Host.UseSerilog();
//builder.Logging.AddConsole();

var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
var azureAdConfig = builder.Configuration.GetSection("AzureAd").Get<AzureAdSettings>();

if (environment == Environments.Development)
{
    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Debug()
    .WriteTo.Console());

    ////// Configure SecretClient with DefaultAzureCredential
    //builder.Services.AddSingleton(_ =>
    //{
    //    var vaultUri = new Uri(builder.Configuration["KeyVault:VaultUri"]);
    //    return new SecretClient(vaultUri, new DefaultAzureCredential());
    //});

    //// Get VaultUri from config
    //string vaultUri = builder.Configuration["KeyVault:VaultUri"];

    //var secretClient = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
    ////// Example: retrieve a secret
    //KeyVaultSecret secret = secretClient.GetSecret("jwt-secret");
    //secretValue = secret.Value;
    
    //builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());
}
else
{
    var keyVaultUri = builder.Configuration["KeyVault:VaultUri"];
    if (string.IsNullOrWhiteSpace(keyVaultUri))
    {
        throw new ArgumentNullException("KeyVault:VaultUri");
    }

    //var secretClient = new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential());
    //builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());

    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .WriteTo.ApplicationInsights(
        new TelemetryConfiguration
        {
            ConnectionString = builder.Configuration["ApplicationInsightsConnectionString"]
        }, TelemetryConverter.Traces));
}

//var azureAdConfig = builder.Configuration.GetSection("AzureAd").Get<AzureAdSettings>();
var azureAdB2CConfig = builder.Configuration.GetSection("AzureAdB2C").Get<AzureAdB2cSettings>();
var swaggerConfig = builder.Configuration.GetSection("SwaggerConfiguration").Get<SwaggerSettings>();


builder.Services.AddControllers(options =>
{
    // ensure API returns 406 Not Acceptable when requested media type not supported
    options.ReturnHttpNotAcceptable = true;

    // Apply [Produces("application/json")] globally so controllers don't need to decorate themselves.
    options.Filters.Add(new ProducesAttribute("application/json"));
}).AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
      options.JsonSerializerOptions.WriteIndented = true;
  });

builder.Services.AddEndpointsApiExplorer();
builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();
//builder.Services.AddApplicationInsightsTelemetry();
// Register Application Insights SDK so ASP.NET Core telemetry (requests, exceptions, dependencies) is collected.
// Use the connection string from appsettings.json; this is preferred over setting InstrumentationKey.
//builder.Services.AddApplicationInsightsTelemetry(options =>
//{
//    options.ConnectionString = builder.Configuration["ApplicationInsightsConnectionString"];
//});

//REVIOUS B2C COMMENT OUT
//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddJwtBearer(options =>
//    {
//        options.Authority = azureAdB2CConfig.Authority;
//        options.Audience = azureAdB2CConfig.ClientId;
//        options.TokenValidationParameters = new TokenValidationParameters
//        {
//            ValidateIssuer = true,
//            ValidIssuers = new[]
//            {
//                // policies issuers
//                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.SignUpSignInPolicyId}/v2.0/",
//                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.ResetPasswordPolicyId}/v2.0/",
//                $"https://togolesesolidarity.b2clogin.com/togolesesolidarity.onmicrosoft.com/{azureAdB2CConfig.EditProfilePolicyId}/v2.0/",
//                $"https://togolesesolidarity.b2clogin.com/{azureAdB2CConfig.TenantId}/v2.0/"
//            },
//            ValidateAudience = true,
//            ValidAudience = azureAdB2CConfig.ClientId,
//            ValidateLifetime = true,
//            ValidateIssuerSigningKey = true
//        };
//    });

builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection("Stripe"));
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.Configure<AzureAdSettings>(builder.Configuration.GetSection("AzureAd"));
builder.Services.Configure<KeyvaultSettings>(builder.Configuration.GetSection("KeyVault"));
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

builder.Services.AddScoped<IMailFactory, MailFactory>();
builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<ICampaignRepository, CampaignRepository>();
builder.Services.AddScoped<ITokenService, TogoleseSolidarity.Application.Services.TokenService>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<IHashingService, HashingService>();


builder.Services.AddMemoryCache();

//#if DEBUG
//builder.Services.AddScoped<IMailService, LocalMailService>();
//#else
//builder.Services.AddScoped<IMailService, CloudMailService>();
//#endif

builder.Services.AddScoped<IAuthorizationHandler, PrivilegeHandler>();

//// Configure SecretClient with DefaultAzureCredential
builder.Services.AddSingleton(_ =>
{
    var vaultUri = new Uri(builder.Configuration["KeyVault:VaultUri"]);
    return new SecretClient(vaultUri, new DefaultAzureCredential());
});

// Get VaultUri from config
string vaultUri = builder.Configuration["KeyVault:VaultUri"];

var secretClient = new SecretClient(new Uri(vaultUri), new DefaultAzureCredential());
//// Example: retrieve a secret
KeyVaultSecret secret = secretClient.GetSecret("jwt-secret");

builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
options.TokenValidationParameters = new TokenValidationParameters
{
    ValidateIssuer = true,
    ValidateAudience = true,
    ValidateLifetime = true,
    ValidateIssuerSigningKey = true,

    ValidIssuer = azureAdConfig.Issuer,
    ValidAudience = azureAdConfig.Audience,
    IssuerSigningKey = new SymmetricSecurityKey(
        Convert.FromBase64String(secret.Value)) // must match CreateToken
};
});

//builder.Services.AddAuthorization(options =>
//{
//    options.AddPolicy("AdminPrivilege", policy =>
//    {
//        policy.RequireAuthenticatedUser();
//        policy.RequireClaim("city", "Antwerp");
//    });
//});

//builder.Services.AddAuthentication("Bearer")
//    .AddJwtBearer(options =>
//    {
//        options.TokenValidationParameters = new TokenValidationParameters
//        {
//            ValidateIssuer = true,
//            ValidateAudience = true,
//            ValidateIssuerSigningKey = true,
//            ValidIssuer = builder.Configuration["Authentication:Issuer"], //authority value(only accept token created by the issuer which is our api)
//            ValidAudience = builder.Configuration["Authentication:Audience"],//who is the intended recipient of the token
//            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(builder.Configuration["Authentication:SecretForKey"] ?? string.Empty))
//        };
//    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminPrivilege", policy =>
    {
        //policy.AddRequirements(new PrivilegeRequirement { Role = "admin", ApplicationId = 1 });
        policy.Requirements.Add(new PrivilegeRequirement());
    });
});

builder.Services.AddApiVersioning(setupAction =>
{
    setupAction.ReportApiVersions = true;
    setupAction.AssumeDefaultVersionWhenUnspecified = true;
    setupAction.DefaultApiVersion = new ApiVersion(1, 0);
}).AddMvc()
.AddApiExplorer(setupAction =>
{
    setupAction.GroupNameFormat = "'v'VVV";
    setupAction.SubstituteApiVersionInUrl = true;
});

// Register DbContext using runtime environment and fail fast if connection string is missing
var connectionString = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetConnectionString("DefaultConnectionString")
    : builder.Configuration.GetConnectionString("WebConnectionString");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string is not configured. " +
        "Ensure ConnectionStrings:DefaultConnectionString (for Development) or ConnectionStrings:WebConnectionString (for Production) " +
        "is present in your appsettings and that the __ASPNETCORE_ENVIRONMENT__ is set correctly.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// Register CORS policy to ensure preflight requests receive proper Access-Control-Allow-* headers
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        policy.WithOrigins("https://red-water-08711f00f.6.azurestaticapps.net", "https://localhost:7031")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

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

var mapperConfig = new MapperConfiguration(mc =>
{
    mc.AddProfile(new Profiles());
});
builder.Services.AddSingleton(mapperConfig.CreateMapper());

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

var app = builder.Build();
var apiVersionDescriptionProvider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Make the custom exception middleware one of the first middlewares
app.UseForwardedHeaders();

//TODO: add health check endpoint middleware here

app.UseMiddleware<ExceptionHandlerMiddleware>();


//app.UseForwardedHeaders();

//if (app.Environment.IsDevelopment())
//{
//    app.UseSwagger();

app.UseSwaggerUI(setupAction =>
    {
        foreach (var description in apiVersionDescriptionProvider.ApiVersionDescriptions)
        {
            setupAction.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                description.GroupName.ToUpperInvariant());
        }
    });
//}

app.UseHttpsRedirection();
app.UseRouting();

// Apply the named CORS policy here so OPTIONS (preflight) responses include the CORS headers
app.UseCors("AllowSpecificOrigins");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
