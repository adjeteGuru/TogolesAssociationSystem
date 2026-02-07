using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;


namespace TogoleseSolidarity.Web.Pages;

public class PaymentSuccessComponent : ComponentBase
{
    [Inject]
    public IMembershipService MembersipService { get; set; }

    [Parameter]
    public Guid ContributionId { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await MembersipService.ConfirmMembershipPaymentAsync(new ContributionToUpdate { Id = ContributionId });
    }
}
