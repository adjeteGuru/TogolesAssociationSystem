using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMembershipComponent : ComponentBase, IDisposable
{
    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IMembershipService MembershipService { get; set; }

    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public MembershipContributionToAdd ContributionToAdd { get; set; }

    [Parameter]
    public bool Edit { get; set; }

    [Parameter]
    public bool IsAlertVisible { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public MemberRead? Member { get; set; }

    [Parameter]
    public string? AlertMessage { get; set; }

    [Parameter]
    public Guid ContributionId { get; set; }

    protected bool isSubmitting = false;


    protected override void OnInitialized()
    {
        ContributionToAdd = new MembershipContributionToAdd();
    }
    protected override async Task OnParametersSetAsync()
    {
        AlertMessage = string.Empty;
        SetEditMode();
        AlertService.OnAlert += HandleAlert;

        if (Edit)
        {
            Member ??= await MemberService.GetMemberByIdAsync(Id);
            SetCurrentMemberToContributeDetails();
        }
        else
        {
            ContributionToAdd = new MembershipContributionToAdd();
        }
    }

    private void HandleAlert(string message)
    {
        IsAlertVisible = true;
        AlertMessage = message;
    }

    protected async Task Submit()
    {
        isSubmitting = true;

        if (ContributionToAdd.MemberId == Guid.Empty && string.IsNullOrEmpty(ContributionToAdd.ContributionName))
        {
            return;
        }

        var contributionReadDto = await MembershipService.CreateMembershipAsync(ContributionToAdd);
        
        ContributionId = contributionReadDto.Id;

        Member ??= new MemberRead();

        Member.Memberships.Add(contributionReadDto);

        Navigation.NavigateTo(contributionReadDto.PaymentUrl, forceLoad: true);

        Reset();
    }

    private void Reset()
    {
        ContributionToAdd = new MembershipContributionToAdd();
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
        ContributionToAdd.MemberFirstName = Member.FirstName;
        ContributionToAdd.MemberLastName = Member.LastName;
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
