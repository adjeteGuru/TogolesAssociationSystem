using Microsoft.AspNetCore.Authorization;

namespace TogoleseSolidarity.Application.Configurations;

public class PrivilegeRequirement : IAuthorizationRequirement
{
    public string? Role { get; set; }
    public int ApplicationId { get; set; }
}
