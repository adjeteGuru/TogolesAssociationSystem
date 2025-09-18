using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace TogoleseSolidarity.SystemsTests.Helpers;

public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger, UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Simulate unauthorized access if header is present
        if (Request.Headers.TryGetValue("X-Test-Unauthorized", out var unauthorizedValue) &&
            string.Equals(unauthorizedValue, "true", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.Fail("Unauthorized for test"));
        }

        // Simulate forbidden access if header is present
        if (Request.Headers.TryGetValue("X-Test-Forbidden", out var forbiddenValue) &&
            string.Equals(forbiddenValue, "true", StringComparison.OrdinalIgnoreCase))
        {
            // Return a principal with no claims to simulate forbidden
            var emptyPrincipal = new ClaimsPrincipal();
            var emptyTicket = new AuthenticationTicket(emptyPrincipal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(emptyTicket));
        }

        // Default: return a test user with claims
        var claims = new[]
        {
            new Claim(ClaimTypes.Name, "Test user"),
            new Claim(ClaimTypes.Email, "brandan@mail.com"),
            new Claim("emails", "brandan@mail.com"),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
