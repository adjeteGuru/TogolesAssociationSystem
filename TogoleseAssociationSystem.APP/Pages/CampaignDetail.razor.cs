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

    //public MemberRead? Member { get; set; }
    public ContributionPurposeReadDto ContributionPurpose { get; set; } = new();

    public List<MemberRead> PaidMemberReads { get; set; } = new();
    public List<MemberRead> UnpaidMemberReads { get; set; } = new();

    protected decimal TotalCount { get; private set; }

    protected override void OnInitialized()
    {
        //Member = new MemberRead();
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        ContributionPurpose = new ContributionPurposeReadDto();
    }

    protected override async Task OnParametersSetAsync()
    {
        //Member = await MemberService.GetMemberByIdAsync(Id);
        ContributionPurpose = await ContributionPurposeService.GetCampaignByIdAsync(Id);
        PaidMemberReads = await GetMembersByContributionStatusAsync(Id, PaymentStatus.Completed);
        UnpaidMemberReads = await GetUnpaidMembersAsync(Id);
    }

    private async Task<List<MemberRead>> GetMembersByContributionStatusAsync(Guid campaignId, PaymentStatus status)
    {
        if (status == PaymentStatus.Completed)
            TotalCount = 0;

        var allMembers = (await MemberService.GetAllExistingMembersAsync()).Where(m => m != null).ToList();

        var filteredMembers = allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == status && c.Amount != 0))
            .ToList();

        foreach (var member in filteredMembers)
        {
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount != 0 && x.PaymentStatus == status && x.ContributionPurposeId == campaignId)
                .ToList() ?? [];

            if (status == PaymentStatus.Completed)
                TotalCount += member.Memberships.Sum(m => m?.Amount ?? 0);
        }

        return filteredMembers;
    }

    private async Task<List<MemberRead>> GetUnpaidMembersAsync(Guid campaignId)
    {
        var allMembers = (await MemberService.GetAllExistingMembersAsync()).Where(m => m != null).ToList();

        var unpaidMembers = allMembers
            .Where(m => m.Memberships != null &&
                        !m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == PaymentStatus.Completed) &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.Amount == 0))
            .ToList();

        foreach (var member in unpaidMembers)
        {
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount == 0 && x.PaymentStatus == PaymentStatus.Unpaid && x.ContributionPurposeId == campaignId)
                .ToList() ?? [];
        }

        return unpaidMembers;
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");
}
