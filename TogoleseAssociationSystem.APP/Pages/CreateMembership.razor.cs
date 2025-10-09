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
    public ICampaignService ContributionPurposeService { get; set; } = default!;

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

    // Cancellation token management for async operations
    private readonly CancellationTokenSource _cts = new();

    protected async override Task OnInitializedAsync()
    {
        // Subscribe once to avoid duplicate handlers on parameter updates.
        AlertService.OnAlert += HandleAlert;

        try
        {
            var campaigns = await ContributionPurposeService.GetAllOpenedCampaignsAsync();
            ContributionPurposes = campaigns?.ToList() ?? [];
        }
        catch
        {
            ContributionPurposes = new List<ContributionPurposeReadDto>();
        }

        ContributionToAdd ??= new MembershipContributionToAdd();
    }

    protected override async Task OnParametersSetAsync()
    {
        AlertMessage = string.Empty;

        SetEditMode();

        if (Edit)
        {
            if (Member == null && Id != Guid.Empty)
            {
                try
                {
                    Member = await MemberService.GetMemberByIdAsync(Id);
                }
                catch
                {
                    Member = null;
                }
            }

            SetCurrentMemberToContributeDetails();
        }
        else
        {
            ContributionToAdd = new MembershipContributionToAdd();
        }
    }

    private void HandleAlert(string message)
    {
        // Ensure UI updates happen on the renderer thread
        _ = InvokeAsync(() =>
        {
            IsAlertVisible = true;
            AlertMessage = message;
            StateHasChanged();
        });
    }

    protected async Task Submit()
    {
        if (isSubmitting)
            return;

        isSubmitting = true;
        try
        {
            var selectedCampaign = ContributionPurposes.FirstOrDefault(x => x.Id == ContributionToAdd.ContributionPurposeId);
            if (selectedCampaign != null)
            {
                ContributionToAdd.ContributionPurposeName = selectedCampaign.PurposeName ?? ContributionToAdd.ContributionPurposeName;
            }

            if (ContributionToAdd.MemberId == Guid.Empty && string.IsNullOrEmpty(ContributionToAdd.ContributionPurposeName))
            {
                // Show validation alert and stop submitting
                IsAlertVisible = true;
                AlertMessage = "Please select a member or a campaign.";
                await InvokeAsync(StateHasChanged);
                return;
            }
            var existingMemberId = await MemberService.CheckExistingMemberByNameAsync(ContributionToAdd.MemberFirstName, ContributionToAdd.MemberLastName, null);
            //check if member has already paid for the selected campaign
            if (existingMemberId != Guid.Empty)
            {
                var existingContributions = Member?.Memberships?.Where(m => m.ContributionPurposeId == ContributionToAdd.ContributionPurposeId && m.PaymentStatus == PaymentStatus.Paid && m.MemberId == existingMemberId);
                IsAlertVisible = true;
                AlertMessage = $"{ContributionToAdd.MemberFirstName} {ContributionToAdd.MemberLastName} has already paid for the selected campaign. Please select another campaign or click Go back Home.";
                await InvokeAsync(StateHasChanged);
                return;
            }
            var contributionReadDto = await MembershipService.CreateMembershipAsync(ContributionToAdd);

            if (contributionReadDto == null)
            {
                IsAlertVisible = true;
                AlertMessage = "Failed to create membership contribution.";
                return;
            }

            ContributionId = contributionReadDto.Id;

            Member ??= new MemberRead();
            Member.Memberships ??= [];
            Member.Memberships.Add(contributionReadDto);

            // Navigate to payment URL. Use forceLoad only for absolute/external URLs.
            if (!string.IsNullOrWhiteSpace(contributionReadDto.PaymentUrl))
            {
                var paymentUrl = contributionReadDto.PaymentUrl!;
                var isExternal = Uri.TryCreate(paymentUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
                Navigation.NavigateTo(paymentUrl, forceLoad: isExternal);
            }

            await ResetAsync();
        }
        catch (OperationCanceledException)
        {
            // ignore cancellation
        }
        catch (Exception ex)
        {
            IsAlertVisible = true;
            AlertMessage = ex.Message;
        }
        finally
        {
            isSubmitting = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    protected async Task NavigateToHome()
    {
        await JSRuntime.InvokeVoidAsync("history.back");
    }

    // Replacement method implementation follows.
    private async Task ResetAsync()
    {
        // 1. Reset the contribution input model
        ContributionToAdd = new MembershipContributionToAdd();

        // 2. Ensure submitting flag is cleared
        isSubmitting = false;

        // 3. Inform the user that the task is complete and they should use the Go Back home button
        IsAlertVisible = true;
        AlertMessage = "Contribution completed successfully. Please click the 'Go Back home' button to return.";

        // 4. Ensure UI updates happen on the Blazor renderer thread
        await InvokeAsync(StateHasChanged);
    }

    protected async Task GoBack()
    {
        try
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }
        catch
        {
            // Fallback: navigate to root if JS interop fails
            Navigation.NavigateTo("/", forceLoad: false);
        }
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
        try
        {
            AlertService.OnAlert -= HandleAlert;
        }
        catch
        {
            // ignore if already removed or disposed
        }

        if (!_cts.IsCancellationRequested)
        {
            _cts.Cancel();
            _cts.Dispose();
        }

        GC.SuppressFinalize(this);
    }
}
