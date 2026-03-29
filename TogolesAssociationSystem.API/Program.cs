using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using AutoMapper;
using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Serialization;
using TogoleseSolidarity.API.Middleware;
using TogoleseSolidarity.Application.AutoMapper;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;
using TogoleseSolidarity.Infrastructure.Repositories;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Debug()
    .WriteTo.Console()
    .CreateLogger();


WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
//builder.Host.UseSerilog();
//builder.Logging.AddConsole();

string? environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
AzureAdSettings? azureAdConfig = builder.Configuration.GetSection("AzureAd").Get<AzureAdSettings>();

//if (environment == Environments.Development)
//{
//    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
//    .MinimumLevel.Debug()
//    .WriteTo.Console());
//}
//else
//{
//    var keyVaultUri = builder.Configuration["KeyVault:VaultUri"];
//    if (string.IsNullOrWhiteSpace(keyVaultUri))
//    {
//        throw new ArgumentNullException("KeyVault:VaultUri");
//    }

//    //var secretClient = new SecretClient(new Uri(keyVaultUri), new DefaultAzureCredential());
//    //builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());

//    builder.Host.UseSerilog((context, loggerConfiguration) => loggerConfiguration
//    .MinimumLevel.Debug()
//    .WriteTo.Console()
//    .WriteTo.ApplicationInsights(
//        new TelemetryConfiguration
//        {
//            ConnectionString = builder.Configuration["ApplicationInsightsConnectionString"]
//        }, TelemetryConverter.Traces));
//}

SwaggerSettings? swaggerConfig = builder.Configuration.GetSection("SwaggerConfiguration").Get<SwaggerSettings>();


builder.Services.AddControllers(options =>
{
    // ensure API returns 406 Not Acceptable when requested media type not supported
    options.ReturnHttpNotAcceptable = true;

    // Apply [Produces("application/json")] globally so controllers don't need to decorate themselves.
    options.Filters.Add(new ProducesAttribute("application/json"));

    // Configure cache profiles for different endpoint types (Phase 3 Optimization)
    options.CacheProfiles.Add("Default30",
        new CacheProfile
        {
            Duration = 30, // 30 seconds
            Location = ResponseCacheLocation.Any,
            VaryByQueryKeys = new[] { "*" }
        });

    options.CacheProfiles.Add("Short60",
        new CacheProfile
        {
            Duration = 60, // 1 minute
            Location = ResponseCacheLocation.Any,
            VaryByQueryKeys = new[] { "*" }
        });

    options.CacheProfiles.Add("Medium300",
        new CacheProfile
        {
            Duration = 300, // 5 minutes
            Location = ResponseCacheLocation.Any,
            VaryByQueryKeys = new[] { "*" }
        });

    options.CacheProfiles.Add("NoCache",
        new CacheProfile
        {
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true
        });
}).AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
      options.JsonSerializerOptions.WriteIndented = true;
  });

builder.Services.AddEndpointsApiExplorer();
builder.Services.ConfigureOptions<ConfigureSwaggerOptions>();
builder.Services.Configure<StripeSettings>(builder.Configuration.GetSection("Stripe"));
//builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.Configure<AzureAdSettings>(builder.Configuration.GetSection("AzureAd"));
builder.Services.Configure<KeyvaultSettings>(builder.Configuration.GetSection("KeyVault"));
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // If you are behind a single trusted proxy, optionally add:
    // options.KnownProxies.Add(IPAddress.Parse("YOUR_PROXY_IP"));
});

//builder.Services.AddScoped<IMailFactory, MailFactory>();
builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<ICampaignRepository, CampaignRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<IHashingService, HashingService>();
builder.Services.AddMemoryCache();

// Add Response Caching for performance optimization
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024;
    options.UseCaseSensitivePaths = false;
});

// Configure Azure Key Vault for Production
if (!builder.Environment.IsDevelopment())
{
    string? vaultUriString = builder.Configuration["KeyVault:VaultUri"];

    if (string.IsNullOrWhiteSpace(vaultUriString))
    {
        throw new InvalidOperationException(
            "KeyVault:VaultUri is not configured for production environment.");
    }

    SecretClient secretClient = new SecretClient(new Uri(vaultUriString), new DefaultAzureCredential());

    // Add Key Vault to configuration - all secrets become available via their Key Vault names
    builder.Configuration.AddAzureKeyVault(secretClient, new KeyVaultSecretManager());

    Log.Information("Azure Key Vault configured successfully from {VaultUri}", vaultUriString);
}
else
{
    Log.Information("Development mode: Using secrets from appsettings.json");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Retrieve signing key from configuration (loaded from Key Vault in production, appsettings in dev)
    string signingKey = builder.Configuration["signingkey-secret"]
        ?? throw new InvalidOperationException("JWT signing key 'signingkey-secret' not found in configuration");

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = azureAdConfig.Issuer,
        ValidAudience = azureAdConfig.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(
               Convert.FromBase64String(signingKey))
    };
});


builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminPrivilege", policy =>
    {
        policy.Requirements.Add(new PrivilegeRequirement());
    });

builder.Services.AddSingleton<IAuthorizationHandler, PrivilegeHandler>();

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
string? connectionString = builder.Environment.IsDevelopment()
    ? builder.Configuration.GetConnectionString("DefaultConnectionString")
    : builder.Configuration.GetConnectionString("WebConnectionString");//WebConnectionString

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Database connection string is not configured. ");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("WebConnectionString"));
});

// Register CORS policy to ensure preflight requests receive proper Access-Control-Allow-* headers
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {

        policy.WithOrigins(builder.Environment.IsDevelopment()
            ? new[] { "https://localhost:7214" }
            : new[] { "https://togolesesolidarityweb-a3bqhbeqgzb7f8aj.centralindia-01.azurewebsites.net" })
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("X-Total-Count");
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



//builder.Services.Configure<OpenIdConnectOptions>(builder.Configuration.GetSection("AzureAdB2C"));
builder.Services.AddSwaggerGen();

MapperConfiguration mapperConfig = new MapperConfiguration(mc =>
{
    mc.AddProfile(new Profiles());
});

builder.Services.AddSingleton(mapperConfig.CreateMapper());

static void AddSwaggerXmlComments(SwaggerGenOptions options)
{
    foreach (string xmlDocFile in Directory.EnumerateFiles(AppContext.BaseDirectory, "*.XML"))
        options.IncludeXmlComments(xmlDocFile);
}

WebApplication app = builder.Build();
IApiVersionDescriptionProvider apiVersionDescriptionProvider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

// Make the custom exception middleware one of the first middlewares
app.UseForwardedHeaders();

//TODO: add health check endpoint middleware here

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.UseSwaggerUI(setupAction =>
    {
        foreach (ApiVersionDescription description in apiVersionDescriptionProvider.ApiVersionDescriptions)
        {
            setupAction.SwaggerEndpoint(
                $"/swagger/{description.GroupName}/swagger.json",
                description.GroupName.ToUpperInvariant());
        }
    });
//}
app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseRouting();

// Add Response Caching middleware (Phase 3 Optimization)
// Must be before UseAuthorization to cache before auth headers are processed
app.UseResponseCaching();

// CORS should be applied before auth if you rely on exposed response headers
app.UseCors("AllowSpecificOrigins");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.UseSwagger();
app.Run();

//public partial class Program { }
