using Microsoft.AspNetCore.Authorization;

namespace TogoleseSolidarity.Core.Auth;

public class PrivilegeRequirement : IAuthorizationRequirement
{
    public string? Role { get; set; }
    public int ApplicationId { get; set; }
}
