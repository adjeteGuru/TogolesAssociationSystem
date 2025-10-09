using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.APP.Services;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class UnpaidCampaignHistoryComponent : ComponentBase, IDisposable
{
    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    public MemberRead CurrentMember { get; set; } = new MemberRead();
    public IEnumerable<MemberRead> Members { get; set; } = Enumerable.Empty<MemberRead>();
    public IEnumerable<UnpaidContributionLogDto> UnpaidContributionLogDtos { get; set; } = Enumerable.Empty<UnpaidContributionLogDto>();
    public ContributionPurposeReadDto ContributionPurposeReadDto { get; set; } = new ContributionPurposeReadDto();
    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; } = new List<ContributionPurposeReadDto>();

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    public AdminState AdminState { get; set; }

    // Track which member's input is visible and the entered amount
    protected (MemberRead member, Guid campaignKey)? showAmountInputFor;
    protected decimal amountInput = 0;
    protected bool showConfirmModal = false;
    protected MemberRead? confirmModalMember;
    protected Guid? confirmModalCampaignKey;

    private bool isAdmin = false;
    protected decimal TotalCount { get; private set; }

    // Handler method used for subscribing/unsubscribing
    private void AdminStateOnChange()
    {
        // Update local flag and request UI refresh
        isAdmin = AdminState.IsAdmin;
        _ = InvokeAsync(StateHasChanged);
    }

    protected override async Task OnInitializedAsync()
    {
        // Subscribe to AdminState changes
        // Note: assumes AdminState exposes a public event or Action named OnChange.
        AdminState.OnChange += AdminStateOnChange;

        isAdmin = AdminState.IsAdmin;

        ContributionPurposes = await ContributionPurposeService.GetAllClosedCampaignsAsync();
        Members = await MemberService.GetAllExistingMembersAsync();
        UnpaidContributionLogDtos = await ContributionPurposeService.FetchUnpaidContributionLogsAsync();
    }

    protected string GetCampaignName(IGrouping<Guid, MemberRead> groupedMember)
    {
        var camapign = ContributionPurposes.FirstOrDefault(cp => cp.Id == groupedMember.Key);
        return camapign?.PurposeName ?? "Unknown";
    }

    protected IOrderedEnumerable<IGrouping<Guid, MemberRead>> GetGroupedMembersByUnpaidCampaign()
    {
        var unpaidPurposeIds = UnpaidContributionLogDtos.Select(u => u.ContributionPurposeId).Distinct();

        var grouped = unpaidPurposeIds
            .Select(purposeId =>
                new
                {
                    PurposeId = purposeId,
                    Members = Members.Where(m =>
                        m.Memberships == null ||
                        !m.Memberships.Any(mc => mc.ContributionPurposeId == purposeId && mc.DateOfContribution != null))
                })
            .Where(g => g.Members.Any())
            .SelectMany(g => g.Members.Select(m => new { g.PurposeId, Member = m }))
            .GroupBy(x => x.PurposeId, x => x.Member)
            .OrderBy(g => g.Key);

        return grouped;
    }

    protected void CloseConfirmModal()
    {
        showConfirmModal = false;
        confirmModalMember = null;
        confirmModalCampaignKey = null;
    }

    protected void ShowConfirmModal(MemberRead member, Guid campaignKey)
    {
        confirmModalMember = member;
        confirmModalCampaignKey = campaignKey;
        showConfirmModal = true;
    }

    protected async Task ConfirmModalYes()
    {
        showConfirmModal = false;
        if (confirmModalMember != null && confirmModalCampaignKey.HasValue)
        {
            await ConfirmPaidAsync(confirmModalMember, confirmModalCampaignKey.Value);
        }
        confirmModalMember = null;
        confirmModalCampaignKey = null;
    }

    public async Task MarkContributionAsPaidAsync(MemberRead member, Guid campaignId, decimal amount)
    {
        var membership = member.Memberships?
            .FirstOrDefault(mc => mc.ContributionPurposeId == campaignId);

        if (membership == null)
        {
            membership = new MembershipContributionReadDto
            {
                Id = Guid.NewGuid(),
                ContributionPurposeId = campaignId,
                MemberId = member.Id,
                Amount = (long)amount,
                PaymentStatus = PaymentStatus.Paid,
                DateOfContribution = DateTime.Today
            };

            if (member.Memberships == null)
            {
                member.Memberships = new List<MembershipContributionReadDto>();
            }
            member.Memberships.Add(membership);
        }
        else if (membership.PaymentStatus != PaymentStatus.Paid)
        {
            membership.PaymentStatus = PaymentStatus.Paid;
            membership.Amount = (long)amount;
            membership.DateOfContribution = DateTime.Today;
        }

        await MemberService.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto
        {
            MembershipContributionId = membership.Id,
            PaymentStatus = membership.PaymentStatus,
            Amount = membership.Amount,
            DateOfContribution = membership.DateOfContribution ?? DateTime.Today
        });

        await ContributionPurposeService.RemoveUnpaidContributionLogAsync(new UnpaidToRemoveDto
        {
            MemberId = member.Id,
            ContributionPurposeId = campaignId
        });

        UnpaidContributionLogDtos = await ContributionPurposeService.FetchUnpaidContributionLogsAsync();

        StateHasChanged();
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void ShowAmountInput(MemberRead member, Guid campaignKey)
    {
        if (!isAdmin)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }
        showAmountInputFor = (member, campaignKey);
        amountInput = 0;
    }

    protected string? validationMessage;

    protected async Task ConfirmPaidAsync(MemberRead member, Guid campaignKey)
    {
        if (amountInput > 0)
        {
            await MarkContributionAsPaidAsync(member, campaignKey, amountInput);
            showAmountInputFor = null;
            amountInput = 0;
            validationMessage = null;
        }
        else
        {
            validationMessage = "Amount must be greater than zero.";
        }
    }

    protected void CancelAmountInput()
    {
        showAmountInputFor = null;
        amountInput = 0;
    }

    protected decimal GetTotalCollectedForCampaign(Guid campaignId)
    {
        return Members
            .Where(member => member.Memberships != null)
            .SelectMany(member => member.Memberships!)
            .Where(m => m.ContributionPurposeId == campaignId && m.PaymentStatus == PaymentStatus.Paid)
            .Sum(m => (decimal)m.Amount);
    }

    // Unsubscribe from AdminState changes to avoid memory leaks
    public void Dispose()
    {
        try
        {
            AdminState.OnChange -= AdminStateOnChange;
        }
        catch
        {
            // Ignore if AdminState is null or OnChange not present; defensive.
        }
    }
}
