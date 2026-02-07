using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class UnpaidCampaignHistoryComponent : ComponentBase, IDisposable
{
    [Inject]
    public ICampaignService CampaignService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public NavigationManager Navigation { get; set; } = default!;
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = null!;

    public MemberRead CurrentMember { get; set; } = new MemberRead();
    public IEnumerable<MemberRead> Members { get; set; } = Enumerable.Empty<MemberRead>();
    public IEnumerable<UnpaidContributionLogDto> UnpaidContributionLogDtos { get; set; } = Enumerable.Empty<UnpaidContributionLogDto>();
    public CampaignReadDto Campaign { get; set; } = new CampaignReadDto();
    public IEnumerable<CampaignReadDto> Campaigns { get; set; } = new List<CampaignReadDto>();

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    // Track which member's input is visible and the entered amount
    protected (MemberRead member, Guid campaignKey)? showAmountInputFor;
    protected decimal amountInput = 0;
    protected bool showConfirmModal = false;
    protected MemberRead? confirmModalMember;
    protected Guid? confirmModalCampaignKey;

    // Search filter
    protected string searchLastName = string.Empty;

    private bool isAdminFromClaim = false;
    protected decimal TotalCount { get; private set; }
    protected override async Task OnInitializedAsync()
    {
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        var isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out var parsedFlag))
        {
            isAdminFromClaim = parsedFlag;
        }

        Campaigns = await CampaignService.GetAllClosedCampaignsAsync();
        Members = await MemberService.GetAllExistingMembersAsync();
        UnpaidContributionLogDtos = await CampaignService.FetchUnpaidContributionLogsAsync();
    }

    protected string GetCampaignName(IGrouping<Guid, MemberRead> groupedMember)
    {
        var camapign = Campaigns.FirstOrDefault(cp => cp.Id == groupedMember.Key);
        return camapign?.CampaignName ?? "Unknown";
    }

    protected decimal? GetCampaignAmount(Guid campaignId)
    {
        var campaign = Campaigns.FirstOrDefault(cp => cp.Id == campaignId);
        return campaign?.Amount ?? 0;
    }

    protected void ShowConfirmModalForMember(MemberRead member, Guid campaignKey)
    {
        if (!isAdminFromClaim)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }
        
        var campaignAmount = GetCampaignAmount(campaignKey);
        amountInput = campaignAmount ?? 0;
        confirmModalMember = member;
        confirmModalCampaignKey = campaignKey;
        showConfirmModal = true;
    }

    protected IOrderedEnumerable<IGrouping<Guid, MemberRead>> GetGroupedMembersByUnpaidCampaign()
    {
        var unpaidCampaignIds = UnpaidContributionLogDtos.Select(u => u.CampaignId).Distinct();

        // Filter members by last name if search is active
        var filteredMembers = Members;
        if (!string.IsNullOrWhiteSpace(searchLastName))
        {
            filteredMembers = Members.Where(m =>
                m.LastName != null &&
                m.LastName.Contains(searchLastName, StringComparison.OrdinalIgnoreCase));
        }

        var grouped = unpaidCampaignIds
            .Select(campaignId =>
                new
                {
                    CampaignId = campaignId,
                    Members = filteredMembers.Where(m =>
                        m.Memberships == null ||
                        !m.Memberships.Any(mc => mc.CampaignId == campaignId && mc.DateOfContribution != null))
                })
            .Where(g => g.Members.Any())
            .SelectMany(g => g.Members.Select(m => new { g.CampaignId, Member = m }))
            .GroupBy(x => x.CampaignId, x => x.Member)
            .OrderBy(g => g.Key);

        return grouped;
    }

    protected void OnSearchChanged(ChangeEventArgs e)
    {
        searchLastName = e.Value?.ToString() ?? string.Empty;
        StateHasChanged();
    }

    protected void ClearSearch()
    {
        searchLastName = string.Empty;
        StateHasChanged();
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
            .FirstOrDefault(mc => mc.CampaignId == campaignId);

        if (membership == null)
        {
            membership = new ContributionReadDto
            {
                Id = Guid.NewGuid(),
                CampaignId = campaignId,
                MemberId = member.Id,
                MemberName = $"{member.FirstName} {member.LastName}",
                Amount = (long)amount,
                PaymentStatus = PaymentStatus.Paid,
                DateOfContribution = DateTime.Today
            };

            if (member.Memberships == null)
            {
                member.Memberships = [];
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
            ContributionId = membership.Id,
            MemberId = member.Id,
            CampaignId = campaignId,
            PaymentStatus = membership.PaymentStatus,
            Amount = membership.Amount,
            Currency = membership.Currency ?? "GBP",
            DateOfContribution = membership.DateOfContribution ?? DateTime.Today
        });

        await CampaignService.RemoveUnpaidContributionLogAsync(new UnpaidToRemoveDto
        {
            MemberId = member.Id,
            CampaignId = campaignId
        });

        UnpaidContributionLogDtos = await CampaignService.FetchUnpaidContributionLogsAsync();

        StateHasChanged();
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void ShowAmountInput(MemberRead member, Guid campaignKey)
    {
        if (!isAdminFromClaim)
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
            .Where(m => m.CampaignId == campaignId && m.PaymentStatus == PaymentStatus.Paid)
            .Sum(m => (decimal)m.Amount);
    }

    // Unsubscribe from AdminState changes to avoid memory leaks
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
