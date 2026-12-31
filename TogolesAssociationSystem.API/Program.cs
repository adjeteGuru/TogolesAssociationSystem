using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using System.Security.Claims;
using TogoleseSolidarity.API.BackgroundServices;
using TogoleseSolidarity.API.Middleware;
using TogoleseSolidarity.Application.Configurations;
using TogoleseSolidarity.Application.Services;
using TogoleseSolidarity.Domain.Interfaces;
using TogoleseSolidarity.Infrastructure.Database;
using TogoleseSolidarity.Infrastructure.Repositories;
using TokenService = TogoleseSolidarity.Application.Services.TokenService;


Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Warning()
    .WriteTo.Console()
    .CreateLogger();

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
// Only enable Azure Monitor exporter when a connection string is configured to avoid
// throwing in test environments or when Application Insights isn't set up.
string? _azureMonitorConn = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]
    ?? Environment.GetEnvironmentVariable("APPLICATIONINSIGHTS_CONNECTION_STRING")
    ?? builder.Configuration["AzureMonitor:ConnectionString"];

if (!string.IsNullOrWhiteSpace(_azureMonitorConn))
{
    builder.Services.AddOpenTelemetry()
        .UseAzureMonitor();
}
else
{
    // Register OpenTelemetry without Azure Monitor exporter in local/test runs
    builder.Services.AddOpenTelemetry();
}

if (builder.Environment.IsDevelopment())
{
    builder.Host.UseSerilog((context, loggerConfiguration) =>
        loggerConfiguration
            .MinimumLevel.Debug()
            .WriteTo.Console());
}
else
{
    builder.Host.UseSerilog((context, loggerConfiguration) =>
        loggerConfiguration
            .MinimumLevel.Warning()
            .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.Authentication", Serilog.Events.LogEventLevel.Error)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", Serilog.Events.LogEventLevel.Warning)
            .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
            .WriteTo.Console());
}

SwaggerSettings? swaggerConfig = builder.Configuration.GetSection("SwaggerConfiguration").Get<SwaggerSettings>();

//string? stripeSk = builder.Configuration["Stripe:SecretKey"];
//string? stripeSk = builder.Configuration.GetSection("Stripe:SecretKey").Value;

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
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("JwtOptions"));
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // If you are behind a single trusted proxy, optionally add:
    // options.KnownProxies.Add(IPAddress.Parse("YOUR_PROXY_IP"));
});

//builder.Services.AddScoped<IMailFactory, MailFactory>();
//builder.Services.AddScoped<IStripePaymentService, StripePaymentService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<ICampaignService, CampaignService>();
builder.Services.AddScoped<IDeathCampaignContactService, DeathCampaignContactService>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<IClaimRepository, ClaimRepository>();
builder.Services.AddScoped<ICampaignRepository, CampaignRepository>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<ITokenRepository, TokenRepository>();
builder.Services.AddScoped<IHashingService, HashingService>();
//builder.Services.AddSingleton(new StripeClient(stripeSk));
builder.Services.AddMemoryCache();

// Add background service for automatic token cleanup
builder.Services.AddHostedService<TokenCleanupService>();

// Add Response Caching for performance optimization
builder.Services.AddResponseCaching(options =>
{
    options.MaximumBodySize = 1024;
    options.UseCaseSensitivePaths = false;
});

// Apply separate IP-based limits to public/session authentication endpoints.
// Use a distributed gateway limiter as well when the API runs on multiple instances.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("AuthLogin", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("AuthRegister", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("AuthRefresh", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 30,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("AuthPasswordReset", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 3,
            Window = TimeSpan.FromHours(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("NextOfKinLookup", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));

    options.AddPolicy("AuthLogout", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Retrieve signing key from configuration
    // Priority order: App Service Config → Key Vault → appsettings.json
    string? signingKey = builder.Configuration["JwtOptions:SigningkeySecret"];

    if (string.IsNullOrWhiteSpace(signingKey))
    {
        string errorMessage = builder.Environment.IsDevelopment()
            ? "JWT signing key 'SigningkeySecret' not found. Add it to appsettings.Development.json"
            : "JWT signing key 'SigningkeySecret' not found. Ensure it's configured in:\n" +
              "  1. Azure App Service Configuration (recommended), OR\n" +
              "  2. Azure Key Vault, OR\n" +
              "  3. Environment variables";

        Log.Error("Missing signing key: {Error}", errorMessage);
        throw new InvalidOperationException(errorMessage);
    }

    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["JwtOptions:Issuer"],
        ValidAudience = builder.Configuration["JwtOptions:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(
            Convert.FromBase64String(signingKey))
    };

    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var identity = context.Principal?.Identity as ClaimsIdentity;
            string? subject = identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? identity?.FindFirst("sub")?.Value;
            if (identity == null || !Guid.TryParse(subject, out var id))
            {
                context.Fail("Invalid member identity.");
                return;
            }

            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var member = await db.Members.AsNoTracking()
                .Where(m => m.Id == id && m.IsActive)
                .Select(m => new { m.IsAdmin })
                .SingleOrDefaultAsync();
            if (member == null)
            {
                context.Fail("Member account is inactive or unavailable.");
                return;
            }

            bool assertsAdmin = identity.Claims.Any(c =>
                                ((string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(c.Type, "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/isAdmin", StringComparison.OrdinalIgnoreCase)) &&
                 bool.TryParse(c.Value, out bool flag) && flag) ||
                (c.Type == ClaimTypes.Role && string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase)));
            if (!assertsAdmin) return;

            if (!member.IsAdmin)
            {
                foreach (var claim in identity.Claims.Where(c =>
                    string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(c.Type, "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/isAdmin", StringComparison.OrdinalIgnoreCase) ||
                    (c.Type == ClaimTypes.Role && string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase))).ToList())
                    identity.RemoveClaim(claim);
            }
        }
    };

    Log.Debug("JWT Bearer authentication configured with issuer: {Issuer}",
        options.TokenValidationParameters.ValidIssuer);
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

// The initial migration is separate from runtime provider support.
// Unknown values must never silently fall back to SQL Server.
string databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
if (string.Equals(databaseProvider, "PostgreSQL", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "PostgreSQL is not enabled at runtime. Validate the separate initial migration and PostgreSQL API integration before enabling it.");
}
if (!string.Equals(databaseProvider, "SqlServer", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException($"Unsupported database provider '{databaseProvider}'.");
}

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
    //string? connString = builder.Configuration.GetConnectionString("WebConnectionString");
    options.UseSqlServer(connectionString);
});

string[]? configuredOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
bool hasConfiguredOrigins = configuredOrigins is { Length: > 0 };
if (hasConfiguredOrigins)
{
    configuredOrigins = configuredOrigins!.Select(origin =>
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) ||
            (uri.Scheme != Uri.UriSchemeHttps &&
             !(builder.Environment.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) ||
            !string.IsNullOrEmpty(uri.UserInfo) || uri.AbsolutePath != "/" ||
            !string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment))
            throw new InvalidOperationException("Cors:AllowedOrigins must contain only HTTPS website origins without paths or credentials.");
        return uri.GetLeftPart(UriPartial.Authority);
    }).ToArray();
}

// Register CORS policy to ensure preflight requests receive proper Access-Control-Allow-* headers
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        // Allow both local development and production static web apps
        string[] allowedOrigins = hasConfiguredOrigins ? configuredOrigins! : builder.Environment.IsDevelopment()
            ? new[] {
                "https://localhost:7214",
                "http://localhost:7214",
                "http://127.0.0.1:5099",
                "http://127.0.0.1:5101",
                "http://127.0.0.1:5102",
                "http://localhost:5099",
                "http://localhost:5101",
                "http://localhost:5102"
              }
            : new[] {
                "https://localhost:7214",
                "https://togosolidaritystatic.z29.web.core.windows.net"
              };

        policy.SetIsOriginAllowed(origin =>
            allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase) ||
            (!hasConfiguredOrigins && builder.Environment.IsDevelopment() &&
             Uri.TryCreate(origin, UriKind.Absolute, out Uri? uri) &&
             (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
             (string.Equals(uri.Host, "localhost", StringComparison.OrdinalIgnoreCase) ||
              uri.Host == "127.0.0.1")))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders(
                  "X-Total-Count", "X-Page-Number", "X-Page-Size", "X-Total-Pages",
                  "X-Paid-Total-Count", "X-Paid-Page-Number", "X-Paid-Page-Size", "X-Paid-Total-Pages",
                  "X-Unpaid-Total-Count", "X-Unpaid-Page-Number", "X-Unpaid-Page-Size", "X-Unpaid-Total-Pages");
    });
});

//builder.Services.Configure<OpenIdConnectOptions>(builder.Configuration.GetSection("AzureAdB2C"));
builder.Services.AddSwaggerGen();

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

    // Keep the local development database schema aligned with checked-in migrations.
    // This is intentionally Development-only; production schema changes remain pipeline-controlled.
    using IServiceScope migrationScope = app.Services.CreateScope();
    AppDbContext developmentDb = migrationScope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (developmentDb.Database.IsRelational())
    {
        ILogger<Program> startupLogger = migrationScope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        startupLogger.LogInformation(
            "Local API database target: {DataSource}/{Database}",
            developmentDb.Database.GetDbConnection().DataSource,
            developmentDb.Database.GetDbConnection().Database);
        developmentDb.Database.Migrate();
    }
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

app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();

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
