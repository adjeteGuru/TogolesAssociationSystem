using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CampaignDetailComponent : ComponentBase, IAsyncDisposable
{
    [Inject] public IMemberService MemberService { get; set; } = default!;
    [Inject] public ICampaignService ContributionPurposeService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = default!;

    [Parameter] public Guid Id { get; set; }

    public ContributionPurposeReadDto Campaign { get; set; } = new();
    public List<MemberRead> PaidMemberReads { get; set; } = new();
    public List<MemberRead> UnpaidMemberReads { get; set; } = new();
    protected decimal TotalCount { get; private set; }

    private CancellationTokenSource? _cts;

    protected override void OnInitialized()
    {
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        Campaign = new ContributionPurposeReadDto();
    }

    protected override async Task OnParametersSetAsync()
    {
        // Always fetch fresh data (caching removed)
        // Cancel previous work
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            // Fetch contribution purpose and members concurrently
            var campaignTask = ContributionPurposeService.GetCampaignByIdAsync(Id);
            var allMembersTask = MemberService.GetAllExistingMembersAsync();

            await Task.WhenAll(campaignTask, allMembersTask).WaitAsync(ct);

            ct.ThrowIfCancellationRequested();

            Campaign = await campaignTask;
            var allMembers = (await allMembersTask)?.Where(m => m != null).ToList() ?? [];

            // Compute lists (get both paid & unpaid from single helper)
            TotalCount = 0M;
            var (paidMembers, unpaidMembers) = GetMembersByContributionForAGivenCampaign(allMembers, Id, accumulateTotal: true);

            PaidMemberReads = paidMembers?.ToList() ?? [];
            UnpaidMemberReads = unpaidMembers?.ToList() ?? [];
        }
        catch (OperationCanceledException)
        {
            // expected when navigation/parameters change quickly; swallow
        }
        catch
        {
            // swallow or log as appropriate; keep state as-is to avoid throwing from lifecycle method
            throw;
        }
    }

    private (IEnumerable<MemberRead> paidMembers, IEnumerable<MemberRead> unpaidMembers) GetMembersByContributionForAGivenCampaign(List<MemberRead> allMembers, Guid campaignId, bool accumulateTotal)
    {
        if (allMembers == null || allMembers.Count == 0)
            return (Enumerable.Empty<MemberRead>(), Enumerable.Empty<MemberRead>());

        var paidList = new List<MemberRead>();
        var unpaidList = new List<MemberRead>();

        foreach (var member in allMembers)
        {
            var campaignMemberships = member.Memberships?
                .Where(c => c != null && c.ContributionPurposeId == campaignId)
                .ToList() ?? [];

            var paidEntries = campaignMemberships
                .Where(c => c != null
                            && c.PaymentStatus == PaymentStatus.Paid
                            && (c?.Amount ?? 0) != 0)
                .ToList() ?? [];

            if (paidEntries.Count > 0)
            {
                var paidMember = new MemberRead
                {
                    Id = member.Id,
                    FirstName = member.FirstName,
                    LastName = member.LastName,
                    Telephone = member.Telephone,
                    Memberships = paidEntries,
                    Claims = member.Claims != null ? [.. member.Claims] : []
                };
                paidList.Add(paidMember);

                if (accumulateTotal)
                {
                    TotalCount += paidEntries.Sum(m => (decimal?)(m?.Amount ?? 0)) ?? 0M;
                }

                continue;
            }

            var unpaidEntries = campaignMemberships
                .Where(c => c != null
                            && c.PaymentStatus == PaymentStatus.Unpaid
                            && (c?.Amount ?? 0) == 0)
                .ToList() ?? new List<MembershipContributionReadDto?>();

            // If the member has no entries for this campaign at all, create a synthetic unpaid entry
            if (unpaidEntries.Count == 0)
            {
                var syntheticUnpaid = new MembershipContributionReadDto
                {
                    Id = Guid.Empty,
                    ContributionPurposeId = campaignId,
                    ContributionPurposeName = null,
                    Amount = 0,
                    MemberId = member.Id,
                    PaymentStatus = PaymentStatus.Unpaid
                };
                unpaidEntries = new List<MembershipContributionReadDto?> { syntheticUnpaid };
            }

            var unpaidMember = new MemberRead
            {
                Id = member.Id,
                FirstName = member.FirstName,
                LastName = member.LastName,
                Telephone = member.Telephone,
                Memberships = unpaidEntries,
                Claims = member.Claims != null ? new List<ClaimReadDto?>(member.Claims) : new List<ClaimReadDto?>()
            };
            unpaidList.Add(unpaidMember);

            if (accumulateTotal)
            {
                TotalCount += unpaidEntries.Sum(m => (decimal?)(m?.Amount ?? 0)) ?? 0M;
            }
        }

        return (paidList, unpaidList);
    }

    protected async Task GoBack()
    {
        try
        {
            // Try to navigate to a logical index/list page if known
            NavigationManager.NavigateTo("/campaigns");
            await Task.CompletedTask;
        }
        catch
        {
            // Fallback to JS history.back if available
            await JSRuntime.InvokeVoidAsync("history.back");
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        await Task.CompletedTask;
    }
}
