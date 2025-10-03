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
    protected override async Task OnInitializedAsync()
    {
        Member = new MemberRead();
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        ContributionPurpose = new ContributionPurposeReadDto();

       // ContributionPurposes = (await ContributionPurposeService.GetAllAsync()).ToList();
    }
    //protected override void OnInitialized()
    //{
    //    Member = new MemberRead();
    //    PaidMemberReads = new List<MemberRead>();
    //    UnpaidMemberReads = new List<MemberRead>();
    //}

    protected override async Task OnParametersSetAsync()
    {
        Member = await MemberService.GetMemberByIdAsync(Id);

        ContributionPurpose = await ContributionPurposeService.GetByIdAsync(Id);

        PaidMemberReads = await GetMembersPaidContributionByCampaignId(Id);

        UnpaidMemberReads = await GetMembersUnpaidContributionByCampaignId(Id);

        if (Member is not null)
        {
            TotalCount = CalculateTotalContribution();
        }
        else
        {
            //AlertMessage = DisplayAlert();
            ////Navigation.NavigateTo("/accessdenied");
        }
    }

    private async Task<List<MemberRead>> GetMembersPaidContributionByCampaignId(Guid campaignId)
    {
        var allMembers = await MemberService.GetAllExistingMembersAsync();
        return allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == PaymentStatus.Completed))
            .ToList();
    }

    private async Task<List<MemberRead>> GetMembersUnpaidContributionByCampaignId(Guid campaignId)
    {
        var allMembers = await MemberService.GetAllExistingMembersAsync();
        return allMembers
            .Where(m => m.Memberships != null &&
                        !m.Memberships.Any(c => c.ContributionPurposeId == campaignId && c.PaymentStatus == PaymentStatus.Unpaid))
            .ToList();
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    public decimal CalculateTotalContribution()
    {
        if (Member?.Memberships != null)
        {
            return Member.Memberships
                .Where(m => m != null && m.ContributionPurposeId == Id && m.PaymentStatus == PaymentStatus.Completed)
                .Sum(m => m?.Amount ?? 0);
        }
        else
        {
            return 0;
        }
    }
}
