using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Pages
{
    public class ReportItemComponent : ComponentBase
    {
        [Parameter]
        public MemberRead Member { get; set; }

        [Parameter]
        public int RowNumber { get; set; }
    }
}
