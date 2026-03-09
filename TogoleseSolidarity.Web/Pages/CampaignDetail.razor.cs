using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.Web.Pages;

public class CampaignDetailComponent : ComponentBase, IAsyncDisposable
{
    [Inject] public IMemberService MemberService { get; set; } = default!;
    [Inject] public ICampaignService ContributionPurposeService { get; set; } = default!;
    [Inject] public NavigationManager NavigationManager { get; set; } = default!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = default!;
    [Inject] public AuthenticationStateProvider AuthStateProvider { get; set; } = null!;
    [Inject] public ILogger<CampaignDetailComponent> Logger { get; set; } = default!;

    [Parameter] public Guid Id { get; set; }

    public CampaignReadDto Campaign { get; set; } = new();
    public List<MemberRead> PaidMemberReads { get; set; } = new();
    public List<MemberRead> UnpaidMemberReads { get; set; } = new();
    protected decimal TotalCount { get; private set; }

    // Pagination for paid members
    protected int paidCurrentPage = 1;
    protected int paidPageSize = 20;
    protected int paidTotalPages = 1;
    protected int paidTotalCount = 0;

    // Pagination for unpaid members
    protected int unpaidCurrentPage = 1;
    protected int unpaidPageSize = 20;
    protected int unpaidTotalPages = 1;
    protected int unpaidTotalCount = 0;

    protected bool isLoadingPaid = false;
    protected bool isLoadingUnpaid = false;

    // Search filters for paid and unpaid lists
    protected string searchPaidLastName = string.Empty;
    protected string searchUnpaidLastName = string.Empty;

    private CancellationTokenSource? _cts;

    private bool isAdminFromClaim = false;

    protected override void OnInitialized()
    {
        PaidMemberReads = [];
        UnpaidMemberReads = [];
    }

    protected override async Task OnParametersSetAsync()
    {
        // Always fetch fresh data (caching removed)
        // Cancel previous work
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;
        var authState = await AuthStateProvider.GetAuthenticationStateAsync();
        var user = authState.User;

        var isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out var parsedFlag))
        {
            isAdminFromClaim = parsedFlag;
        }

        try
        {
            // Fetch campaign and use new optimized endpoint for members
            Campaign = await ContributionPurposeService.GetCampaignByIdAsync(Id);

            ct.ThrowIfCancellationRequested();

            // Use optimized API endpoint that returns paid/unpaid members pre-filtered with pagination
            var membersResponse = await MemberService.GetCampaignMembersAsync(
                Id, 
                paidCurrentPage, 
                paidPageSize, 
                unpaidCurrentPage, 
                unpaidPageSize);

            PaidMemberReads = membersResponse.PaidMembers?.ToList() ?? [];
            UnpaidMemberReads = membersResponse.UnpaidMembers?.ToList() ?? [];
            TotalCount = membersResponse.TotalAmount;

            // Extract pagination metadata
            paidTotalCount = membersResponse.PaidTotalCount;
            paidTotalPages = membersResponse.PaidTotalPages;
            unpaidTotalCount = membersResponse.UnpaidTotalCount;
            unpaidTotalPages = membersResponse.UnpaidTotalPages;

            Logger.LogInformation("Campaign {CampaignId} loaded: {PaidCount}/{PaidTotal} paid (page {PaidPage}), {UnpaidCount}/{UnpaidTotal} unpaid (page {UnpaidPage}), Total: {Total}",
                Id, PaidMemberReads.Count, paidTotalCount, paidCurrentPage, UnpaidMemberReads.Count, unpaidTotalCount, unpaidCurrentPage, TotalCount);
        }
        catch (OperationCanceledException)
        {
            // expected when navigation/parameters change quickly; swallow
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error loading campaign details for campaign: {CampaignId}", Id);
            // swallow or log as appropriate; keep state as-is to avoid throwing from lifecycle method
        }
    }

    private (IEnumerable<MemberRead> paidMembers, IEnumerable<MemberRead> unpaidMembers) GetMembersByContributionForAGivenCampaign(
        List<MemberRead> allMembers,
        Guid campaignId,
        decimal campaignAmount,
        bool accumulateTotal)
    {
        if (allMembers == null || allMembers.Count == 0)
            return (Enumerable.Empty<MemberRead>(), Enumerable.Empty<MemberRead>());

        var paidList = new List<MemberRead>();
        var unpaidList = new List<MemberRead>();

        foreach (var member in allMembers)
        {
            var campaignMemberships = member.Memberships?
                .Where(c => c != null && c.CampaignId == campaignId)
                .ToList() ?? [];

            var paidEntries = campaignMemberships
                .Where(c => c != null
                            && c.PaymentStatus == PaymentStatus.Paid
                            && (c?.Amount ?? 0) != 0)
                .ToList() ?? [];

            var maskedTelephone = MaskTelephone(member.Telephone, isAdminFromClaim);

            if (paidEntries.Count > 0)
            {
                var paidMember = new MemberRead
                {
                    Id = member.Id,
                    FirstName = member.FirstName,
                    LastName = member.LastName,
                    Telephone = maskedTelephone,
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

            // For unpaid members, check if they have any unpaid entries
            var unpaidEntries = campaignMemberships
                .Where(c => c != null && c.PaymentStatus == PaymentStatus.Unpaid)
                .ToList() ?? [];

            // If the member has no entries for this campaign at all, create a synthetic unpaid entry
            // with the campaign's expected contribution amount
            if (unpaidEntries.Count == 0)
            {
                var syntheticUnpaid = new ContributionReadDto
                {
                    Id = Guid.Empty,
                    CampaignId = campaignId,
                    CampaignName = null,
                    Amount = (long)campaignAmount, // Use campaign amount for unpaid members
                    MemberId = member.Id,
                    PaymentStatus = PaymentStatus.Unpaid
                };
                unpaidEntries = [syntheticUnpaid];
            }
            else
            {
                // Update existing unpaid entries to show the expected campaign amount
                foreach (var unpaidEntry in unpaidEntries)
                {
                    if (unpaidEntry != null && (unpaidEntry.Amount == 0 || unpaidEntry.Amount == null))
                    {
                        unpaidEntry.Amount = (long)campaignAmount;
                    }
                }
            }

            var unpaidMember = new MemberRead
            {
                Id = member.Id,
                FirstName = member.FirstName,
                LastName = member.LastName,
                Telephone = maskedTelephone,
                Memberships = unpaidEntries,
                Claims = member.Claims != null ? [.. member.Claims] : []
            };
            unpaidList.Add(unpaidMember);

            // Note: We don't accumulate unpaid amounts to the total collected
            // as they haven't been paid yet
        }

        return (paidList, unpaidList);
    }

    private static string? MaskTelephone(string? telephone, bool isAdminFromClaim)
    {
        if (string.IsNullOrWhiteSpace(telephone) || isAdminFromClaim)
            return telephone;

        if (telephone.Length <= 3)
            return "XXX";

        return telephone[..^3] + "XXX";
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

    // Search methods for Paid Members
    protected IEnumerable<MemberRead> GetFilteredPaidMembers()
    {
        if (string.IsNullOrWhiteSpace(searchPaidLastName))
            return PaidMemberReads;

        return PaidMemberReads.Where(m =>
            m.LastName != null &&
            m.LastName.Contains(searchPaidLastName, StringComparison.OrdinalIgnoreCase));
    }

    protected void OnPaidSearchInput(ChangeEventArgs e)
    {
        searchPaidLastName = e.Value?.ToString() ?? string.Empty;
    }

    protected void ClearPaidSearch()
    {
        searchPaidLastName = string.Empty;
    }

    // Search methods for Unpaid Members
    protected IEnumerable<MemberRead> GetFilteredUnpaidMembers()
    {
        if (string.IsNullOrWhiteSpace(searchUnpaidLastName))
            return UnpaidMemberReads;

        return UnpaidMemberReads.Where(m =>
            m.LastName != null &&
            m.LastName.Contains(searchUnpaidLastName, StringComparison.OrdinalIgnoreCase));
    }

    protected void OnUnpaidSearchInput(ChangeEventArgs e)
    {
        searchUnpaidLastName = e.Value?.ToString() ?? string.Empty;
    }

    protected void ClearUnpaidSearch()
    {
        searchUnpaidLastName = string.Empty;
    }

    protected int GetPaymentPercentage()
    {
        var totalMembers = (PaidMemberReads?.Count ?? 0) + (UnpaidMemberReads?.Count ?? 0);
        if (totalMembers == 0) return 0;

        var paidCount = PaidMemberReads?.Count ?? 0;
        return (int)Math.Round((double)paidCount / totalMembers * 100);
    }

    // Pagination methods for Paid Members
    protected async Task PaidNextPage()
    {
        if (paidCurrentPage < paidTotalPages)
        {
            paidCurrentPage++;
            await ReloadDataAsync();
        }
    }

    protected async Task PaidPreviousPage()
    {
        if (paidCurrentPage > 1)
        {
            paidCurrentPage--;
            await ReloadDataAsync();
        }
    }

    protected async Task PaidGoToPage(int page)
    {
        if (page >= 1 && page <= paidTotalPages && page != paidCurrentPage)
        {
            paidCurrentPage = page;
            await ReloadDataAsync();
        }
    }

    protected async Task HandlePaidPageSizeChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var newSize))
        {
            paidPageSize = newSize;
            paidCurrentPage = 1; // Reset to first page
            await ReloadDataAsync();
        }
    }

    // Pagination methods for Unpaid Members
    protected async Task UnpaidNextPage()
    {
        if (unpaidCurrentPage < unpaidTotalPages)
        {
            unpaidCurrentPage++;
            await ReloadDataAsync();
        }
    }

    protected async Task UnpaidPreviousPage()
    {
        if (unpaidCurrentPage > 1)
        {
            unpaidCurrentPage--;
            await ReloadDataAsync();
        }
    }

    protected async Task UnpaidGoToPage(int page)
    {
        if (page >= 1 && page <= unpaidTotalPages && page != unpaidCurrentPage)
        {
            unpaidCurrentPage = page;
            await ReloadDataAsync();
        }
    }

    protected async Task HandleUnpaidPageSizeChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var newSize))
        {
            unpaidPageSize = newSize;
            unpaidCurrentPage = 1; // Reset to first page
            await ReloadDataAsync();
        }
    }

    private async Task ReloadDataAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var ct = _cts.Token;

        try
        {
            isLoadingPaid = true;
            isLoadingUnpaid = true;

            var membersResponse = await MemberService.GetCampaignMembersAsync(
                Id, 
                paidCurrentPage, 
                paidPageSize, 
                unpaidCurrentPage, 
                unpaidPageSize);

            PaidMemberReads = membersResponse.PaidMembers?.ToList() ?? [];
            UnpaidMemberReads = membersResponse.UnpaidMembers?.ToList() ?? [];
            TotalCount = membersResponse.TotalAmount;

            paidTotalCount = membersResponse.PaidTotalCount;
            paidTotalPages = membersResponse.PaidTotalPages;
            unpaidTotalCount = membersResponse.UnpaidTotalCount;
            unpaidTotalPages = membersResponse.UnpaidTotalPages;

            await InvokeAsync(StateHasChanged);
        }
        catch (OperationCanceledException)
        {
            // Expected
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error reloading campaign members");
        }
        finally
        {
            isLoadingPaid = false;
            isLoadingUnpaid = false;
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        GC.SuppressFinalize(this);
        await Task.CompletedTask;
    }
}
