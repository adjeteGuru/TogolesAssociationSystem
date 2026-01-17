using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Pages;

public class ReportItemComponent : ComponentBase
{
    [Parameter]
    public MemberRead Member { get; set; } = default!;

    [Parameter]
    public int RowNumber { get; set; }
}
