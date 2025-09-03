using AutoMapper;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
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

var builder = WebApplication.CreateBuilder(args);
var azureAdConfig = builder.Configuration.GetSection("AzureAd").Get<AzureAdSettings>();
var azureAdB2CConfig = builder.Configuration.GetSection("AzureAdB2C").Get<AzureAdB2cSettings>();
var swaggerConfig = builder.Configuration.GetSection("SwaggerConfiguration").Get<SwaggerSettings>();

builder.Services.AddControllers(options =>
    {
    options.ReturnHttpNotAcceptable = true;
}).AddJsonOptions(options =>
  {
      options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.Preserve;
      options.JsonSerializerOptions.WriteIndented = true;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddApplicationInsightsTelemetry();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
   .AddJwtBearer(options =>
   {
       builder.Configuration.Bind("AzureAdB2C", options);
       options.Authority = azureAdB2CConfig!.Authority;
       options.Audience = azureAdB2CConfig!.ClientId;
       options.TokenValidationParameters = new TokenValidationParameters
       {
           ValidateIssuer = true,
           ValidateAudience = true,
           ValidateLifetime = true,
           ValidateIssuerSigningKey = true,
           ValidAudience = azureAdB2CConfig.ClientId,
           ValidIssuer = GetB2CMetadata(azureAdB2CConfig).Issuer,
       };
   });

builder.Services.AddScoped<IAuthorizationHandler, PrivilegeHandler>();
builder.Services.Configure<MailSettings>(builder.Configuration.GetSection("MailSettings"));
builder.Services.AddScoped<IMailFactory, MailFactory>();

#if DEBUG
builder.Services.AddScoped<IMailService, LocalMailService>();
#else
builder.Services.AddScoped<IMailService, CloudMailService>();
#endif

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminPrivilege", policy =>
    {
        policy.Requirements.Add(new PrivilegeRequirement());
    });
});

//builder.Services.AddSwaggerGen(o =>
//{
//    o.AddSecurityDefinition(swaggerConfig.AuthType, new OpenApiSecurityScheme
//    {
//        Name = swaggerConfig.AuthType,
//        Description = swaggerConfig.Description,
//        Type = SecuritySchemeType.OAuth2,
//        Flows = new OpenApiOAuthFlows
//        {
//            Implicit = new OpenApiOAuthFlow
//            {
//                AuthorizationUrl = new Uri(string.Format(swaggerConfig.AuthUrlFormat, azureAdConfig.TenantId), UriKind.RelativeOrAbsolute),
//                Scopes = new Dictionary<string, string>
//                {
//                    {swaggerConfig.Scope, swaggerConfig.AuthScope}
//                }
//            }
//        }
//    });
//    o.AddSecurityRequirement(new OpenApiSecurityRequirement
//    {
//        {
//            new OpenApiSecurityScheme
//            {
//                Reference = new OpenApiReference
//                {
//                    Id = swaggerConfig.AuthType,
//                    Type = ReferenceType.SecurityScheme
//                }
//            }, new List<string>(){ swaggerConfig.AuthScope }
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    app.UseSwaggerUI();
}

app.UseCors(policy => policy.WithOrigins("https://red-water-08711f00f.6.azurestaticapps.net", "https://localhost:7031")
    .AllowAnyMethod()
    .WithHeaders(HeaderNames.ContentType, HeaderNames.Authorization)
    .AllowCredentials());

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseMiddleware<ExceptionHandlerMiddleware>();

app.Run();
