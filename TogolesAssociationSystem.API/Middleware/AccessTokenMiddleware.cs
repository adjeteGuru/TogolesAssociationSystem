using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

public class AccessTokenMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AccessTokenMiddleware> _logger;
    private readonly IConfiguration _configuration;

    public AccessTokenMiddleware(RequestDelegate next, ILogger<AccessTokenMiddleware> logger, IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue("Authorization", out var accessToken) || string.IsNullOrWhiteSpace(accessToken))
        {
            _logger.LogWarning("Access token is missing or invalid.");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Access token is required.");
            return;
        }

        try
        {
            // Fetch the secret key from appsettings.json
            var secretKey = _configuration["JwtSettings:ClientSecret"];
            if (string.IsNullOrEmpty(secretKey))
            {
                throw new Exception("Secret key is not configured.");
            }

            //// Validate the JWT token
            var tokenHandler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5), // Allow a 5-minute clock skew
                ValidateIssuerSigningKey = false, //change later
                ValidIssuer = "https://togolesesolidarity.b2clogin.com/44a4d91c-5c14-4d9f-aaa3-9a7c30f25e63/v2.0/", // Replace with your issuer
                ValidAudience = "363da589-99ba-4069-944a-a8a3147ca765", // Replace with your audience
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)) // Use the secret key from appsettings.json
            };

            //var token = accessToken.ToString().Replace("Bearer ", string.Empty);
            //tokenHandler.ValidateToken(token, validationParameters, out _);

            var token = accessToken.ToString().Replace("Bearer ", string.Empty);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(token);

            _logger.LogInformation("Token expiration: {Exp}, Server time: {Now}",
                jwtToken.ValidTo, DateTime.UtcNow);

            tokenHandler.ValidateToken(token, validationParameters, out _);


        }
        catch (SecurityTokenExpiredException ex)
        {
            _logger.LogWarning("Access token expired: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Access token has expired.");
            return;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Invalid access token: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid access token.");
            return;
        }

        await _next(context); // Pass control to the next middleware
    }

}
