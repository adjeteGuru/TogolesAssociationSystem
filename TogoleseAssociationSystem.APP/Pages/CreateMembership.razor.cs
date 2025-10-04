using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateMembershipComponent : ComponentBase, IDisposable
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IMembershipService MembershipService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public MembershipContributionToAdd ContributionToAdd { get; set; } = new();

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

    public List<ContributionPurposeReadDto> ContributionPurposes { get; set; } = [];
    protected async override Task OnInitializedAsync()
    {
        ContributionToAdd = new MembershipContributionToAdd();
        ContributionPurposes = [.. (await ContributionPurposeService.GetAllOpenedCampaignsAsync())];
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
        var selectedPurpose = ContributionPurposes.FirstOrDefault(x => x.Id == ContributionToAdd.ContributionPurposeId);
        if (selectedPurpose != null)
        {
            ContributionToAdd.ContributionPurposeName = selectedPurpose.PurposeName;
        }

        if (ContributionToAdd.MemberId == Guid.Empty && string.IsNullOrEmpty(ContributionToAdd.ContributionPurposeName))
        {
            return;
        }

        var contributionReadDto = await MembershipService.CreateMembershipAsync(ContributionToAdd);

        ContributionId = contributionReadDto.Id;

        Member ??= new MemberRead();
        if (Member.Memberships == null)
        {
            Member.Memberships = [];
        }
        Member.Memberships.Add(contributionReadDto);

        Navigation.NavigateTo(contributionReadDto.PaymentUrl!, forceLoad: true);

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
        if (Member != null)
        {
            ContributionToAdd.MemberFirstName = Member.FirstName;
            ContributionToAdd.MemberLastName = Member.LastName;
        }
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
