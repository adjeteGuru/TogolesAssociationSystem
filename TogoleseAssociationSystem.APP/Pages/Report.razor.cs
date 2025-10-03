using Microsoft.AspNetCore.Components;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class ReportComponent : ComponentBase
{
    [Inject]
    public IMemberService MemberService { get; set; }


    [Inject]
    public NavigationManager Navigation { get; set; }
    [Inject]
    public IMembershipService MembershipService { get; set; }
    public IEnumerable<MemberRead> Members { get; set; }
    public List<MemberRead> MembersWithContributions { get; set; }
    public List<MembershipContributionReadDto> Memberships { get; set; }

    [Inject]
    public IContributionPurposeService ContributionPurposeService { get; set; }
    public IEnumerable<ContributionPurposeReadDto> ContributionPurposes { get; set; }
    public ContributionPurposeReadDto? ActiveContributionPurpose { get; set; }

    protected decimal TotalCount { get; private set; } = 0;

    protected override async Task OnInitializedAsync()
    {
        //Members = new List<MemberRead>();
        //Memberships = new List<MembershipContributionReadDto>();
        ContributionPurposes = new List<ContributionPurposeReadDto>();
        ContributionPurposes = await ContributionPurposeService.GetAllAsync();
        //ActiveContributionPurpose = ContributionPurposes.FirstOrDefault(p => p.IsOpen);

        //Members = await MemberService.GetMembersAsync(1, int.MaxValue, null);
        //var paidContributions = await MembershipService.GetContributionsPaidAsync();
        //var paidMemberIds = paidContributions
        //    .Where(c => ActiveContributionPurpose != null && c.ContributionName == ActiveContributionPurpose.PurposeName)
        //    .Select(m => m.MemberId)
        //    .Distinct()
        //    .ToHashSet();

        //MembersWithContributions = Members
        //    .Where(member => paidMemberIds.Contains(member.Id))
        //    .ToList();
    }

    public void EditPurpose(Guid id)
    {
        Navigation.NavigateTo($"/campaigndetail/{id}/edit");
    }

    private void CalculateTotalContributionByMember()
    {
       // TotalCount = Member.Memberships.Sum(m => m.Amount);
    }

    protected void NavigateToAddContributionPurpose()
    {
        Navigation.NavigateTo("/campaincreate");
    }

}
