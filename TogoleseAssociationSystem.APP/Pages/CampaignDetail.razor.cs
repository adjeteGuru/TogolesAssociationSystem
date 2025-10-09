using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Collections.Concurrent;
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

    public ContributionPurposeReadDto ContributionPurpose { get; set; } = new();
    public List<MemberRead> PaidMemberReads { get; set; } = new();
    public List<MemberRead> UnpaidMemberReads { get; set; } = new();
    protected decimal TotalCount { get; private set; }

    private CancellationTokenSource? _cts;
    private Guid _lastLoadedId = Guid.Empty;
    private static readonly ConcurrentDictionary<Guid, CachedCampaign> _cache = new();

    private record CachedCampaign(ContributionPurposeReadDto Purpose, List<MemberRead> Paid, List<MemberRead> Unpaid, decimal Total);

    protected override void OnInitialized()
    {
        PaidMemberReads = new List<MemberRead>();
        UnpaidMemberReads = new List<MemberRead>();
        ContributionPurpose = new ContributionPurposeReadDto();
    }

    // Use cancellation to prevent overlapping loads if Id changes
    protected override async Task OnParametersSetAsync()
    {
        // If same id already loaded and in cache, reuse it.
        if (Id != Guid.Empty && _cache.TryGetValue(Id, out var cached))
        {
            ApplyCached(cached);
            return;
        }

        // Cancel previous work
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            // Fetch contribution purpose and members concurrently
            var purposeTask = ContributionPurposeService.GetCampaignByIdAsync(Id);
            var allMembersTask = MemberService.GetAllExistingMembersAsync();

            await Task.WhenAll(purposeTask, allMembersTask).WaitAsync(ct);

            ct.ThrowIfCancellationRequested();

            ContributionPurpose = await purposeTask;
            var allMembers = (await allMembersTask)?.Where(m => m != null).ToList() ?? new List<MemberRead>();

            // Compute lists
            TotalCount = 0M;
            var paid = GetMembersByContributionStatus(allMembers, Id, PaymentStatus.Paid, accumulateTotal: true);
            var unpaid = GetMembersByContributionStatus(allMembers, Id, PaymentStatus.Unpaid, accumulateTotal: false);

            PaidMemberReads = paid;
            UnpaidMemberReads = unpaid;

            // Cache the results for quick reuse
            var toCache = new CachedCampaign(ContributionPurpose, PaidMemberReads, UnpaidMemberReads, TotalCount);
            _cache.AddOrUpdate(Id, toCache, (_, __) => toCache);

            _lastLoadedId = Id;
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

    // Pure helper to filter and optionally sum totals
    private List<MemberRead> GetMembersByContributionStatus(List<MemberRead> allMembers, Guid campaignId, PaymentStatus status, bool accumulateTotal)
    {
        var filteredMembers = allMembers
            .Where(m => m.Memberships != null &&
                        m.Memberships.Any(c => c != null && c.ContributionPurposeId == campaignId && c.PaymentStatus == status && c.Amount != 0))
            .ToList();

        foreach (var member in filteredMembers)
        {
            // filter memberships for this campaign and status
            member.Memberships = member.Memberships?
                .Where(x => x != null && x.Amount != 0 && x.PaymentStatus == status && x.ContributionPurposeId == campaignId)
                .ToList() ?? new List<MembershipContributionReadDto?>();

            if (accumulateTotal)
            {
                // Sum amounts defensively (Amount may be long in DTOs)
                TotalCount += member.Memberships?.Sum(m => (decimal?)(m?.Amount ?? 0)) ?? 0M;
            }
        }

        return filteredMembers;
    }

    private void ApplyCached(CachedCampaign cached)
    {
        ContributionPurpose = cached.Purpose;
        PaidMemberReads = cached.Paid;
        UnpaidMemberReads = cached.Unpaid;
        TotalCount = cached.Total;
        _lastLoadedId = Id;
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
