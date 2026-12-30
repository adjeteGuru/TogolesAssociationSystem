using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class CreateMembershipComponent : ComponentBase, IDisposable
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IMembershipService MembershipService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public ICampaignService CampaignService { get; set; } = default!;

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public ContributionToAdd ContributionToAdd { get; set; } = new();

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

    public List<CampaignReadDto> Campaigns { get; set; } = [];
    public List<CampaignReadDto> FilteredCampaigns { get; set; } = [];
    public CampaignReadDto? SelectedCampaign { get; set; }

    // Cancellation token management for async operations
    private readonly CancellationTokenSource _cts = new();

    protected async override Task OnInitializedAsync()
    {
        // Reset alert state on initialization
        IsAlertVisible = false;
        AlertMessage = string.Empty;

        // Subscribe once to avoid duplicate handlers on parameter updates.
        AlertService.OnAlert += HandleAlert;

        try
        {
            var campaigns = await CampaignService.GetAllOpenedCampaignsAsync();
            Campaigns = campaigns?.ToList() ?? [];
        }
        catch
        {
            Campaigns = [];
        }

        if (ContributionToAdd.DateOfContribution == default)
        {
            ContributionToAdd.DateOfContribution = DateTime.Today;
        }
        ContributionToAdd ??= new ContributionToAdd();
    }

    protected override async Task OnParametersSetAsync()
    {
        IsAlertVisible = false;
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

            // Use optimized API endpoint to get available campaigns (server-side filtering)
            if (Id != Guid.Empty)
            {
                try
                {
                    var availableCampaigns = await CampaignService.GetAvailableCampaignsForMemberAsync(Id);
                    FilteredCampaigns = availableCampaigns?.ToList() ?? new List<CampaignReadDto>();
                }
                catch
                {
                    FilteredCampaigns = new List<CampaignReadDto>();
                }
            }
            else
            {
                FilteredCampaigns = new List<CampaignReadDto>();
            }

            SetCurrentMemberToContributeDetails();
        }
        else
        {
            // For non-edit mode, show all campaigns
            FilteredCampaigns = Campaigns?.ToList() ?? new List<CampaignReadDto>();
            ContributionToAdd = new ContributionToAdd();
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
            var selectedCampaign = Campaigns?.FirstOrDefault(x => x.Id == ContributionToAdd.CampaignId);
            if (selectedCampaign?.ClaimType == ClaimType.Event || SelectedCampaign?.ClaimType == ClaimType.Event)
            {
                IsAlertVisible = true;
                AlertMessage = "Contact an administrator to arrange payment for this event.";
                return;
            }
            if (selectedCampaign != null)
            {
                ContributionToAdd.CampaignName = selectedCampaign.CampaignName ?? ContributionToAdd.CampaignName;
            }

            if (ContributionToAdd.MemberId == Guid.Empty && string.IsNullOrEmpty(ContributionToAdd.CampaignName))
            {
                // Show validation alert and stop submitting
                IsAlertVisible = true;
                AlertMessage = "Please select a member or a campaign.";
                await InvokeAsync(StateHasChanged);
                return;
            }

            // Check if a member with the provided name exists.
            var existingMemberIdResult = await MemberService.CheckExistingMemberByNameAsync(ContributionToAdd.MemberFirstName, ContributionToAdd.MemberLastName, null);

            // Derive existingMemberId safely from the possibly-null Guid? result.
            Guid existingMemberId = existingMemberIdResult ?? Guid.Empty;

            // If we found an existing member, load their contributions and check for a paid contribution for the selected campaign.
            if (existingMemberId != Guid.Empty)
            {
                MemberRead? foundMember = null;
                try
                {
                    // Attempt to get the member's details (memberships) to check payment history.
                    foundMember = await MemberService.GetMemberByIdAsync(existingMemberId);
                }
                catch
                {
                    foundMember = null;
                }

                var alreadyPaid = foundMember?.Memberships?.Any(m =>
                    m != null &&
                    m.CampaignId == ContributionToAdd.CampaignId &&
                    m.PaymentStatus == PaymentStatus.Paid) ?? false;

                if (alreadyPaid)
                {
                    IsAlertVisible = true;
                    var displayName = $"{ContributionToAdd.MemberFirstName} {ContributionToAdd.MemberLastName}".Trim();
                    if (string.IsNullOrWhiteSpace(displayName))
                    {
                        displayName = $"{foundMember?.FirstName} {foundMember?.LastName}".Trim();
                    }

                    AlertMessage = $"{displayName} has already paid for the selected campaign. Please select another campaign or click Go back Home.";
                    await InvokeAsync(StateHasChanged);
                    return;
                }
            }

            // No paid contribution exists for that member + campaign => proceed to create membership.
            var contributionReadDto = await MembershipService.CreateMembershipAsync(ContributionToAdd);

            if (contributionReadDto == null)
            {
                IsAlertVisible = true;
                AlertMessage = "Failed to create membership contribution.";
                await InvokeAsync(StateHasChanged);
                return;
            }

            ContributionId = contributionReadDto.Id;

            Member ??= new MemberRead();
            Member.Memberships ??= new List<ContributionReadDto?>();
            Member.Memberships.Add(contributionReadDto);

            // Navigate to payment URL. Use forceLoad only for absolute/external URLs.
            if (!string.IsNullOrWhiteSpace(contributionReadDto.PaymentUrl))
            {
                var paymentUrl = contributionReadDto.PaymentUrl!;
                var isExternal = Uri.TryCreate(paymentUrl, UriKind.Absolute, out var uri) &&
                                 (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
                Navigation.NavigateTo(paymentUrl, forceLoad: isExternal);
            }
        }
        catch (OperationCanceledException)
        {
            // ignore cancellation
        }
        catch (Exception ex)
        {
            IsAlertVisible = true;
            AlertMessage = ex.Message;
            await InvokeAsync(StateHasChanged);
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

    private async Task ResetAsync()
    {
        // 1. Reset the contribution input model
        ContributionToAdd = new ContributionToAdd();

        // 2. Ensure submitting flag is cleared
        isSubmitting = false;

        // 3. Inform the user that the task is complete and they should use the Go Back home button
        IsAlertVisible = true;
        AlertMessage = "You have paid your contribution successfully. Please click the 'Go Back home' button to return.";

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

    protected string GetInitials(string? firstName, string? lastName)
    {
        var firstInitial = !string.IsNullOrEmpty(firstName) ? firstName[0].ToString().ToUpper() : "";
        var lastInitial = !string.IsNullOrEmpty(lastName) ? lastName[0].ToString().ToUpper() : "";
        return firstInitial + lastInitial;
    }

    public void OnCampaignSelected(ChangeEventArgs e)
    {
        if (Guid.TryParse(e.Value?.ToString(), out var campaignId))
        {
            SelectedCampaign = FilteredCampaigns?.FirstOrDefault(c => c.Id == campaignId);

            // Automatically set the contribution amount from the selected campaign
            if (SelectedCampaign != null && SelectedCampaign.Amount.HasValue)
            {
                ContributionToAdd.Amount = (long?)SelectedCampaign.Amount.Value;
            }
            else
            {
                ContributionToAdd.Amount = 0;
            }
        }
        else
        {
            SelectedCampaign = null;
            ContributionToAdd.Amount = 0;
        }

        StateHasChanged();
    }

    public Task OnCampaignSelectedAsync(Guid campaignId)
    {
        // Update the CampaignId first
        ContributionToAdd.CampaignId = campaignId;

        if (campaignId != Guid.Empty)
        {
            SelectedCampaign = FilteredCampaigns?.FirstOrDefault(c => c.Id == campaignId);

            // Automatically set the contribution amount from the selected campaign
            if (SelectedCampaign != null && SelectedCampaign.Amount.HasValue)
            {
                ContributionToAdd.Amount = (long?)SelectedCampaign.Amount.Value;
            }
            else
            {
                ContributionToAdd.Amount = 0;
            }
        }
        else
        {
            SelectedCampaign = null;
            ContributionToAdd.Amount = 0;
        }

        StateHasChanged();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        try
        {
            if (!_cts.IsCancellationRequested)
            {
                _cts.Cancel();
            }
            _cts?.Dispose();
            AlertService.OnAlert -= HandleAlert;
        }
        catch
        {
            // ignore if already removed or disposed
        }

        GC.SuppressFinalize(this);
    }
}
