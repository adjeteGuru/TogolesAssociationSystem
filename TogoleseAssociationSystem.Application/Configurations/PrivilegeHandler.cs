using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace TogoleseSolidarity.Application.Configurations;

public class PrivilegeHandler : AuthorizationHandler<PrivilegeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PrivilegeRequirement requirement)
    {
        // Determine the ClaimsPrincipal regardless of execution environment (server HttpContext or client)
        ClaimsPrincipal? user = null;

        if (context.Resource is HttpContext httpContext)
        {
            user = httpContext.User;
        }
        else if (context.Resource is ClaimsPrincipal cp)
        {
            user = cp;
        }
        else
        {
            // fallback to context.User (works in many client-side scenarios)
            user = context.User;
        }

        if (user == null || !user.Identity?.IsAuthenticated == true)
        {
            return Task.CompletedTask;
        }

        // look for isAdmin (several possible claim names)
        var isAdminClaim = user.Claims
            .FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(c.Type, "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;

        if (string.IsNullOrEmpty(isAdminClaim))
        {
            // also allow role-based check as fallback
            if (user.IsInRole("Admin") || user.Claims.Any(c => string.Equals(c.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase) && c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase)))
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }

        if (bool.TryParse(isAdminClaim, out var isAdmin) && isAdmin)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
