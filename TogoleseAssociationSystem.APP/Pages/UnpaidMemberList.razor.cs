using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Pages;

public class UnpaidMemberListComponent : ComponentBase
{
    [Parameter]
    public IEnumerable<MemberRead> Members { get; set; }
    //[Parameter]
    //public IEnumerable<UnpaidContributionLogDto> UnpaidContributionLogs { get; set; } = new List<UnpaidContributionLogDto>();
}
