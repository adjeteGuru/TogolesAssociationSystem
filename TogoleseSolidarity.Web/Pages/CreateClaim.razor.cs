using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class CreateClaimComponent : ComponentBase, IDisposable
{
    [Inject]
    public IClaimService? ClaimService { get; set; }

    [Inject]
    public IMemberService? MemberService { get; set; }

    [Inject]
    public NavigationManager? NavigationManager { get; set; }

    [Inject]
    public IJSRuntime? JSRuntime { get; set; }

    [Inject]
    public IAlertService? AlertService { get; set; }
    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    [Parameter]
    public bool IsAlertVisible { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public ClaimToAdd? Claim { get; set; }

    public ClaimReadDto? ClaimReadDto { get; set; }

    [Parameter]
    public MemberRead Member { get; set; } = new();

    [Parameter]
    public bool Edit { get; set; }

    protected bool isSubmitting = false;

    protected override void OnInitialized()
    {
        // Reset alert state on initialization
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        Claim = new ClaimToAdd();
        Member = new MemberRead();
    }

    protected override async Task OnParametersSetAsync()
    {
        Edit = SetEditMode();

        if (Edit)
        {
            await LoadClaimAndMemberDataAsync();
            AlertService!.OnAlert += HandleAlert;
        }
        else
        {
            InitializeNewClaimAndMember();
        }
    }

    private async Task LoadClaimAndMemberDataAsync()
    {
        ClaimReadDto = await ClaimService!.GetClaimByIdAsync(Id);
        Member = await MemberService.GetMemberByIdAsync(Id) ?? new MemberRead();
        SetCurrentMemberToClaimDetails();
    }

    private void InitializeNewClaimAndMember()
    {
        Claim = new ClaimToAdd();
        Member = new MemberRead();
    }

    private void SetCurrentMemberToClaimDetails()
    {
        Claim!.MemberFirstName = Member.FirstName ?? string.Empty;
        Claim.MemberLastName = Member.LastName ?? string.Empty;
        Claim.NextOfKinName = Member.NextOfKin ?? string.Empty;
        Claim.NextOfKinContact = Member.NextOfKinContact ?? string.Empty;
    }

    private bool SetEditMode()
    {
        Edit = Id != Guid.Empty;
        return Edit;
    }

    protected async Task Submit()
    {
        isSubmitting = true;

        if (string.IsNullOrEmpty(Claim!.Name) && string.IsNullOrEmpty(Claim.Description) && Claim.MemberId == Guid.Empty)
        {
            isSubmitting = false;
            return;
        }
        var claimReadDto = await ClaimService!.CreateClaimAsync(Claim);
        if (claimReadDto is null)
        {
            isSubmitting = false;
            return;
        }
        Member ??= new MemberRead();

        Member.Claims.Add(claimReadDto);

        AlertMessage = $"{claimReadDto.Name} has been added successfully.";
        AlertService!.ShowAlert(AlertMessage);

        Reset();

        if (claimReadDto.ClaimType == ClaimType.Death)
        {
            NavigationManager?.NavigateTo("/memberlist");
            return;
        }

        NavigationManager?.NavigateTo($"/memberdetail/{claimReadDto.MemberId}/edit");
    }

    private void Reset()
    {
        Claim = new ClaimToAdd();
        isSubmitting = false;
        StateHasChanged();
    }

    private void HandleAlert(string message)
    {
        IsAlertVisible = true;
        AlertMessage = message;
    }

    protected async Task NavigateToHome()
    {
        await JSRuntime!.InvokeVoidAsync("history.back");
    }

    public void Dispose()
    {
        AlertService!.OnAlert -= HandleAlert;
        GC.SuppressFinalize(this);
    }
}
