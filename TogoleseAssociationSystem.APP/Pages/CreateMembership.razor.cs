using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMembershipComponent : ComponentBase/*, IDisposable*/
{
    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public MembershipContributionToAdd Contribution { get; set; }

    [Parameter]
    public bool Edit { get; set; }

    //[Parameter]
    //public bool IsAlertVisible { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public MemberRead? Member { get; set; }

    [Parameter]
    public MembershipContributionReadDto ContributionReadDto { get; set; }

    [Parameter]
    public string? AlertMessage { get; set; }

    protected bool isSubmitting = false;


    protected override void OnInitialized()
    {
        Contribution = new MembershipContributionToAdd();
    }
    protected override async Task OnParametersSetAsync()
    {
        AlertMessage = string.Empty;
        SetEditMode();
        //AlertService.OnAlert += HandleAlert;

        if (Edit)
        {
            Member ??= await MemberService.GetMemberByIdAsync(Id);
            SetCurrentMemberToContributeDetails();
        }
        else
        {
            Contribution = new MembershipContributionToAdd();
        }
    }

    //private void HandleAlert(string message)
    //{
    //    IsAlertVisible = true;
    //    AlertMessage = message;
    //}

    protected async Task Submit()
    {
        isSubmitting = true;

        if (Contribution.MemberId == Guid.Empty && string.IsNullOrEmpty(Contribution.ContributionName))
        {
            return;
        }

        ContributionReadDto = await MemberService.CreateMembershipAsync(Contribution);
        
        //Navigation.NavigateTo(contribution.PaymentUrl, forceLoad: true);

        // await JSRuntime.InvokeVoidAsync("redirectTo", contribution.PaymentUrl);

        Member ??= new MemberRead();

        Member.Memberships.Add(ContributionReadDto);

        Navigation.NavigateTo(ContributionReadDto.PaymentUrl, forceLoad: true);

        //AlertMessage = $"{ContributionReadDto.ContributionName} has been added successfully.";
        //AlertService.ShowAlert(AlertMessage);

        Reset();
        //Navigation.NavigateTo($"/memberdetail/{contribution.MemberId}/edit");
    }

    private void Reset()
    {
        Contribution = new MembershipContributionToAdd();
        isSubmitting = false;
        StateHasChanged();
    }

    protected async Task GoBack()
    {
        await JSRuntime.InvokeVoidAsync("history.back");
    }

    private bool SetEditMode()
    {
        Edit = Id != Guid.Empty;
        return Edit;
    }

    private void SetCurrentMemberToContributeDetails()
    {
        Contribution.MemberFirstName = Member.FirstName;
        Contribution.MemberLastName = Member.LastName;
    }

    //public void Dispose()
    //{
    //    AlertService.OnAlert -= HandleAlert;
    //    GC.SuppressFinalize(this);
    //}
}
