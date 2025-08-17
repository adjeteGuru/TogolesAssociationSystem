using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Configurations;

public class PrivilegeHandler(IMemberService serviceProvider) : AuthorizationHandler<PrivilegeRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PrivilegeRequirement requirement)
    {
        if (context.Resource is not HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        var email = httpContext.User.Claims.FirstOrDefault(c => c.Type == "emails")?.Value?.Trim('[', ']');
        
        if (string.IsNullOrEmpty(email))
        {
            return Task.CompletedTask;
        }
    
        var member = serviceProvider.GetMemberByEmail(email).Result;
        if (member.IsAdmin)
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}
