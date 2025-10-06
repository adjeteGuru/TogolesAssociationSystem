using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateCampainComponent : ComponentBase
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    [Parameter]
    public bool IsAlertVisible { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IJSRuntime? JSRuntime { get; set; }

    [Parameter]
    public bool Edit { get; set; }

    public ContributionPurposeToAddDto ContributionPurposeToAdd { get; set; } = new();

    protected bool isSubmitting = false;

    protected override void OnInitialized()
    {
        Reset();
    }

    protected async Task Submit()
    {
        isSubmitting = true;
        try
        {
            await ContributionPurposeService.CreateAsync(ContributionPurposeToAdd);

            AlertMessage = $"{ContributionPurposeToAdd.PurposeName} has been added successfully.";
            AlertService!.ShowAlert(AlertMessage);
            
            Reset();
            Navigation.NavigateTo("/contributionreport");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    protected async Task NavigateToHome()
    {
        if (JSRuntime is not null)
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }
    }

    private void Reset()
    {
        ContributionPurposeToAdd = new ContributionPurposeToAddDto();
        isSubmitting = false;
        StateHasChanged();
    }
}
