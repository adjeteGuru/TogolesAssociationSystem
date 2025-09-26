using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;


namespace TogoleseSolidarity.APP.Pages;

public class PaymentSuccessComponent : ComponentBase
{
    [Inject]
    public IMemberService MemberService { get; set; }

    [Parameter]
    public Guid ContributionId { get; set; }

    protected override async Task OnInitializedAsync()
    {
        await MemberService.ConfirmMembershipPaymentAsync(new MembershipContributionToUpdate { Id = ContributionId });
    }
}
