using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Pages;

public class UnpaidMemberItemComponent : ComponentBase
{
    [Parameter]
    public MemberRead Member { get; set; }

    public void MarkedAsPaid(Guid id)
    {
             //  Member.IsPaid = true;
    }

}
