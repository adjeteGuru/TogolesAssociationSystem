using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;


namespace TogoleseSolidarity.Web.Pages;

public class PaymentSuccessComponent : ComponentBase
{
    [Inject]
    public IMembershipService MembersipService { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public Guid ContributionId { get; set; }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            await MembersipService.ConfirmMembershipPaymentAsync(new ContributionToUpdate { Id = ContributionId });

            AlertService.ShowAlert("Payment Processed Successfully!");

            await Task.Delay(2000);
        }
        catch (Exception)
        {
            // If confirmation fails, still redirect but don't show success
        }

        Navigation.NavigateTo("/", forceLoad: true);
    }
}
