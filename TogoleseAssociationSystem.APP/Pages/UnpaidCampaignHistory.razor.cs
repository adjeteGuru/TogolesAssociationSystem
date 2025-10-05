using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Models;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class UnpaidCampaignHistoryComponent : ComponentBase
{
    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;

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

    public async Task MarkContributionAsPaidAsync(MemberRead member, Guid compaignId)
    {
        // 1. Update the member's MembershipContributionReadDto for the given purpose to PaymentStatus.Completed
        var membership = member.Memberships?
            .FirstOrDefault(mc => mc.ContributionPurposeId == compaignId);

        if (membership != null && membership.PaymentStatus != PaymentStatus.Completed)
        {
            membership.PaymentStatus = PaymentStatus.Completed;
            // Optionally, persist this change if you have an update method in your service
            await MemberService.UpdateMemberDetails(new MemberUpdateDto
            {
                Id = member.Id,
                // Map other required fields as needed
                //Memberships = member.Memberships?.ToList()
            });
        }

        // 2. Remove the unpaid log entry for this member and purpose
        var unpaidLog = UnpaidContributionLogDtos
            .FirstOrDefault(u => u.MemberId == member.Id && u.ContributionPurposeId == compaignId);

        if (unpaidLog != null)
        {
            // If you have a service method to remove the log, call it here
            // await ContributionPurposeService.RemoveUnpaidContributionLogAsync(unpaidLog.Id);

            // Remove from the local collection
            UnpaidContributionLogDtos = UnpaidContributionLogDtos
                .Where(u => !(u.MemberId == member.Id && u.ContributionPurposeId == compaignId))
                .ToList();
        }

        // 3. Optionally, refresh the UI
        StateHasChanged();
    }
}
