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

    [Inject]
    public IContributionPurposeService  ContributionPurposeService { get; set; }

    [Inject]
    public IJSRuntime? JSRuntime { get; set; }

    [Parameter]
    public bool Edit { get; set; }

    public ContributionPurposeToAddDto ContributionPurposeToAdd { get; set; }

    protected bool isSubmitting = false;

    protected override void OnInitialized()
    {
        ContributionPurposeToAdd = new ContributionPurposeToAddDto();
    }

    //protected override async Task OnParametersSetAsync()
    //{
    //    Edit = SetEditMode();

    //    //if (Edit)
    //    //{
    //    //    await LoadClaimAndMemberDataAsync();
    //    //}
    //    //else
    //    //{
    //    //    InitializeNewClaimAndMember();
    //    //}
    //}

    protected async Task Submit()
    {
        isSubmitting = true;

        var purposeDto = await ContributionPurposeService.CreateAsync(ContributionPurposeToAdd);
        Reset();

        Navigation?.NavigateTo("/contributionreport");
    }

    protected async Task NavigateToHome()
    {
        await JSRuntime!.InvokeVoidAsync("history.back");
    }
    //private bool SetEditMode()
    //{
    //    Edit = Id != Guid.Empty;
    //    return Edit;
    //}

    private void Reset()
    {
        ContributionPurposeToAdd = new ContributionPurposeToAddDto();
        isSubmitting = false;
        StateHasChanged();
    }
}
