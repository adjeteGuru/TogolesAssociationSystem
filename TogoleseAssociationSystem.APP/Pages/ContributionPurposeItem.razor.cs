using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.APP.Pages;

public class ContributionPurposeItemComponent : ComponentBase
{
    [Parameter]
    public ContributionPurposeReadDto ContributionPurpose { get; set; }

    public void EditPurpose(Guid id)
    {
        // Logic to edit the contribution purpose
    }
}
