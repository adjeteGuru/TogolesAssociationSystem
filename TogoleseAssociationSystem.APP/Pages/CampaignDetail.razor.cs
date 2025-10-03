using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Threading.Tasks;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.Models;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CampaignDetailComponent : ComponentBase
{
    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; } = default!;


    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Parameter]
    public Guid Id { get; set; }

    public int RowNumber { get; }

    public MemberRead? Member { get; set; }

    public ContributionPurposeReadDto ContributionPurpose { get; set; }
    public List<ContributionPurposeReadDto> ContributionPurposes { get; set; } = new();


    public List<MemberRead>? PaidMemberReads { get; set; }
    public List<MemberRead>? UnpaidMemberReads { get; set; }

    protected decimal TotalCount { get; private set; }

    protected override void OnInitialized()
    {
        Member = new MemberRead();
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        ContributionPurpose = new ContributionPurposeReadDto();

       // ContributionPurposes = (await ContributionPurposeService.GetAllAsync()).ToList();
    }

    protected override async Task OnParametersSetAsync()
    {
        Member = await MemberService.GetMemberByIdAsync(Id);
      

        ContributionPurpose = await ContributionPurposeService.GetByIdAsync(Id);

        PaidMemberReads = await GetMembersPaidContributionByCampaignId(Id);

        UnpaidMemberReads = await GetMembersUnpaidContributionByCampaignId(Id);
    }

    private async Task<List<MemberRead>> GetMembersPaidContributionByCampaignId(Guid campaignId)
    {
        TotalCount = 0;

        var allMembers = await MemberService.GetAllExistingMembersAsync();
        var paidMembers = allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == PaymentStatus.Completed && c.Amount != 0))
            .ToList();

        foreach (var member in paidMembers)
        {
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount != 0 && x.PaymentStatus == PaymentStatus.Completed && x.ContributionPurposeId == campaignId)
                .ToList() ?? new List<MembershipContributionReadDto>();

            TotalCount += member.Memberships.Sum(m => m?.Amount ?? 0);
        }

        return paidMembers;
    }

    private async Task<List<MemberRead>> GetMembersUnpaidContributionByCampaignId(Guid campaignId)
    {
        var allMembers = await MemberService.GetAllExistingMembersAsync();
        var unpaidMembers = allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == PaymentStatus.Unpaid && c.Amount != 0))
            .ToList();

        foreach (var member in unpaidMembers)
        {
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount != 0 && x.PaymentStatus == PaymentStatus.Unpaid && x.ContributionPurposeId == campaignId)
                .ToList() ?? new List<MembershipContributionReadDto>();
        }

        return unpaidMembers;
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");
}
