using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateClaimComponent : ComponentBase, IDisposable
{
    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public NavigationManager NavigationManager { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public ClaimToAdd Claim { get; set; }

    public ClaimToUpdate ClaimToUpdate { get; set; }

    public ClaimReadDto ClaimReadDto { get; set; }

    [Parameter]
    public MemberRead Member { get; set; }

    [Parameter]
    public EditContext EditContext { get; set; }

    [Parameter]
    public bool Edit { get; set; }

    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    [Parameter]
    public bool IsAlertVisible { get; set; }

    protected override void OnInitialized()
    {
        Claim = new ClaimToAdd();
        EditContext = new EditContext(Claim);
    }

    protected override async Task OnParametersSetAsync()
    {
        Edit = SetEditMode();

        if (Edit)
        {
            await LoadClaimAndMemberDataAsync();
            AlertService.OnAlert += HandleAlert;
        }
        else
        {
            InitializeNewClaimAndMember();
        }
    }

    private async Task LoadClaimAndMemberDataAsync()
    {
        ClaimReadDto = await MemberService.GetClaimByIdAsync(Id);
        Member = await MemberService.GetMemberByIdAsync(Id);
        SetCurrentMemberToClaimDetails();
    }

    private void InitializeNewClaimAndMember()
    {
        Claim = new ClaimToAdd();
        Member = new MemberRead();
    }

    private void SetCurrentMemberToClaimDetails()
    {
        Claim.MemberFirstName = Member.FirstName;
        Claim.MemberLastName = Member.LastName;
        Claim.NextOfKinName = Member.NextOfKin;
        Claim.NextOfKinContact = Member.NextOfKinContact;
    }

    private bool SetEditMode()
    {
        Edit = Id != Guid.Empty;
        return Edit;
    }

    protected async Task Submit()
    {
        if (string.IsNullOrEmpty(Claim.Name) && string.IsNullOrEmpty(Claim.Description) && Claim.MemberId == Guid.Empty)
        {
            return;
        }
        var claimReadDto = await MemberService.CreateClaimAsync(Claim);
        Member.Claims ??= [];
        Member.Claims.Add(claimReadDto);
        AlertMessage = $"{claimReadDto.Name} has been added successfully.";
        AlertService.ShowAlert(AlertMessage);

        Reset();
        NavigationManager.NavigateTo($"/memberdetail/{claimReadDto.MemberId}/edit");
    }

    private void Reset()
    {
        Claim = new ClaimToAdd();
        StateHasChanged();
    }

    private void HandleAlert(string message)
    {
        IsAlertVisible = true;
        AlertMessage = message;
    }

    protected async Task NavigateToHome()
    {
        await JSRuntime.InvokeVoidAsync("history.back");
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
