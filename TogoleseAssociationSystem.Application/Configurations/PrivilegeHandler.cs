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

        var email = httpContext.User.Claims
             .FirstOrDefault(c => c.Type == "emailaddress" || c.Type == "emails" || c.Type == "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress")?.Value.Trim('[', ']');

        if (string.IsNullOrEmpty(email))
        {
            return Task.CompletedTask;
        }
    
        var member = serviceProvider.GetMemberByEmail(email).Result;
        if (member != null && member.IsAdmin)
        {
            context.Succeed(requirement);
        }
        //if (member is null || member.Id == Guid.Empty && !string.IsNullOrEmpty(member.Telephone) && member.MembershipDate.HasValue)
        //{
        //    context.Succeed(requirement);
        //}
        //else if (member.MembershipDate.HasValue && !string.IsNullOrEmpty(member.Telephone) && member!.IsAdmin)
        //{
        //    context.Succeed(requirement);
        //}
        return Task.CompletedTask;
    }
}
