using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace TogoleseSolidarity.API.Middleware;

public class AccessTokenMiddleware(RequestDelegate next, ILogger<AccessTokenMiddleware> logger, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue("Authorization", out var accessToken) || string.IsNullOrWhiteSpace(accessToken))
        {
            logger.LogWarning("Access token is missing or invalid.");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Access token is required.");
            return;
        }

        try
        {
            var secretKey = configuration["JwtSettings:ClientSecret"];
            if (string.IsNullOrEmpty(secretKey))
            {
                throw new Exception("Secret key is not configured.");
            }

            var tokenHandler = new JwtSecurityTokenHandler();
            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuer = false,
                ValidateAudience = true,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(5),
                ValidateIssuerSigningKey = false,
                ValidIssuer = "https://togolesesolidarity.b2clogin.com/44a4d91c-5c14-4d9f-aaa3-9a7c30f25e63/v2.0/",
                ValidAudience = "363da589-99ba-4069-944a-a8a3147ca765",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
            };

            var token = accessToken.ToString().Replace("Bearer ", string.Empty);
            var jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(token);

            logger.LogInformation("Token expiration: {Exp}, Server time: {Now}",
                jwtToken.ValidTo, DateTime.UtcNow);

            tokenHandler.ValidateToken(token, validationParameters, out _);


        }
        catch (SecurityTokenExpiredException ex)
        {
            logger.LogWarning("Access token expired: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Access token has expired.");
            return;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Invalid access token: {Message}", ex.Message);
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid access token.");
            return;
        }

        await next(context);
    }

}