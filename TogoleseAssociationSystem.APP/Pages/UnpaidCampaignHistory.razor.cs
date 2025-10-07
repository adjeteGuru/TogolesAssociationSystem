using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class UnpaidCampaignHistoryComponent : ComponentBase
{
    [Inject]
    public ICampaignService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    public MemberRead CurrentMember { get; set; } = new MemberRead();
    public IEnumerable<MemberRead> Members { get; set; } = Enumerable.Empty<MemberRead>();
    public IEnumerable<UnpaidContributionLogDto> UnpaidContributionLogDtos { get; set; } = Enumerable.Empty<UnpaidContributionLogDto>();
    public ContributionPurposeReadDto ContributionPurposeReadDto { get; set; } = new ContributionPurposeReadDto();
    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; } = new List<ContributionPurposeReadDto>();

    protected override async Task OnInitializedAsync()
    {
        ContributionPurposes = await ContributionPurposeService.GetAllClosedCampaignsAsync();
        Members = await MemberService.GetAllExistingMembersAsync();
        UnpaidContributionLogDtos = await ContributionPurposeService.FetchUnpaidContributionLogsAsync();
    }

    protected string GetContributionPurposeName(IGrouping<Guid, MemberRead> groupedMember)
    {
        // Find the ContributionPurposeReadDto with the matching key (purposeId)
        var purpose = ContributionPurposes.FirstOrDefault(cp => cp.Id == groupedMember.Key);
        return purpose?.PurposeName ?? "Unknown";
    }

    protected IOrderedEnumerable<IGrouping<Guid, MemberRead>> GetGroupedMembersByUnpaidContributionPurpose()
    {
        // Get all unpaid ContributionPurposeIds
        var unpaidPurposeIds = UnpaidContributionLogDtos.Select(u => u.ContributionPurposeId).Distinct();

        // For each unpaid purpose, find members who have not contributed to it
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

    //public async Task MarkContributionAsPaidAsync(MemberRead member, Guid campaignId, decimal amount)
    //{
    //    var membership = member.Memberships?
    //        .FirstOrDefault(mc => mc.ContributionPurposeId == campaignId);

    //    if (membership != null && membership.PaymentStatus != PaymentStatus.Paid)
    //    {
    //        membership.PaymentStatus = PaymentStatus.Paid;
    //        membership.Amount = (long)amount;
    //        await MemberService.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto
    //        {
    //            MembershipContributionId = membership.Id,
    //            PaymentStatus = membership.PaymentStatus,
    //            Amount = membership.Amount,
    //            Currency = membership.Currency,
    //            DateOfContribution = membership.DateOfContribution ?? DateTime.Today
    //        });
    //    }

    //    var unpaidLog = UnpaidContributionLogDtos
    //        .FirstOrDefault(u => u.MemberId == member.Id && u.ContributionPurposeId == campaignId);

    //    if (unpaidLog != null)
    //    {
    //        UnpaidContributionLogDtos = UnpaidContributionLogDtos
    //            .Where(u => !(u.MemberId == member.Id && u.ContributionPurposeId == campaignId))
    //            .ToList();
    //    }

    //    //UnpaidContributionLogDtos = await ContributionPurposeService.FetchUnpaidContributionLogsAsync();
    //    StateHasChanged();
    //}

    public async Task MarkContributionAsPaidAsync(MemberRead member, Guid campaignId, decimal amount)
    {
        // Find or create the membership for the campaign
        var membership = member.Memberships?
            .FirstOrDefault(mc => mc.ContributionPurposeId == campaignId);

        if (membership == null)
        {
            // If not found, create a new MembershipContributionReadDto and add to the member's list
            membership = new MembershipContributionReadDto
            {
                Id = Guid.NewGuid(),
                ContributionPurposeId = campaignId,
                MemberId = member.Id,
                Amount = (long)amount,
                PaymentStatus = PaymentStatus.Paid,
                DateOfContribution = DateTime.Today
            };

            // Ensure Memberships is initialized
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

        // Update backend
        await MemberService.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto
        {
            MembershipContributionId = membership.Id,
            PaymentStatus = membership.PaymentStatus,
            Amount = membership.Amount,
            DateOfContribution = membership.DateOfContribution ?? DateTime.Today
        });

        // Remove unpaid log in backend
        await ContributionPurposeService.RemoveUnpaidContributionLogAsync(new UnpaidToRemoveDto
        {
            MemberId = member.Id,
            ContributionPurposeId = campaignId
        });

        // Refresh local list from backend
        UnpaidContributionLogDtos = await ContributionPurposeService.FetchUnpaidContributionLogsAsync();

        // Remove the unpaid log from the UI list if present (defensive, in case backend is slow)
        StateHasChanged();
    }


    // Track which member's input is visible and the entered amount
    protected (MemberRead member, Guid campaignKey)? showAmountInputFor;
    protected decimal amountInput = 0;

    protected void ShowAmountInput(MemberRead member, Guid campaignKey)
    {
        showAmountInputFor = (member, campaignKey);
        amountInput = 0;
    }

    // Add a field to hold the validation message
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
}
