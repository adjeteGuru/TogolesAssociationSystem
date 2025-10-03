using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Models;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CampaignDetailComponent : ComponentBase
{
    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Parameter]
    public Guid Id { get; set; }

    public MemberRead? Member { get; set; }
    public ContributionPurposeReadDto ContributionPurpose { get; set; } = new();
    public List<ContributionPurposeReadDto> ContributionPurposes { get; set; } = new();

    public List<MemberRead>? PaidMemberReads { get; set; } = new();
    public List<MemberRead>? UnpaidMemberReads { get; set; } = new();

    protected decimal TotalCount { get; private set; }

    protected override void OnInitialized()
    {
        Member = new MemberRead();
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        ContributionPurpose = new ContributionPurposeReadDto();
    }

    protected override async Task OnParametersSetAsync()
    {
        Member = await MemberService.GetMemberByIdAsync(Id);
        ContributionPurpose = await ContributionPurposeService.GetByIdAsync(Id);
        PaidMemberReads = await GetMembersByContributionStatusAsync(Id, PaymentStatus.Completed);
        UnpaidMemberReads = await GetMembersByContributionStatusAsync(Id, PaymentStatus.Unpaid);
    }

    private async Task<List<MemberRead>> GetMembersByContributionStatusAsync(Guid campaignId, PaymentStatus status)
    {
        if (status == PaymentStatus.Completed)
            TotalCount = 0;

        var allMembers = await MemberService.GetAllExistingMembersAsync();
        var filteredMembers = allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == status && c.Amount != 0))
            .ToList();

        foreach (var member in filteredMembers)
        {
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount != 0 && x.PaymentStatus == status && x.ContributionPurposeId == campaignId)
                .ToList() ?? new List<MembershipContributionReadDto>();

            if (status == PaymentStatus.Completed)
                TotalCount += member.Memberships.Sum(m => m?.Amount ?? 0);
        }

        return filteredMembers;
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");
}
