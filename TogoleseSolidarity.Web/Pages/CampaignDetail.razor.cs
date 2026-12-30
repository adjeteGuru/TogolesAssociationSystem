using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Security.Claims;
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

    // Payment modal state
    protected bool showConfirmModal = false;
    protected MemberRead? confirmModalMember;
    protected Guid? confirmModalCampaignKey;
    protected decimal amountInput = 0;
    protected string? validationMessage;

    private CancellationTokenSource? _cts;
    private Guid? _loadedCampaignId;
    private int _loadedPaidPage = 1;
    private int _loadedUnpaidPage = 1;
    private int _loadedPaidPageSize = 20;
    private int _loadedUnpaidPageSize = 20;
    private Func<Task>? _retryLoad;
    protected bool hasLoadError;
    protected bool hasLoadedMembers;

    private bool isAdminFromClaim = false;
    protected bool IsAdmin => isAdminFromClaim;

    protected override void OnInitialized()
    {
        PaidMemberReads = [];
        UnpaidMemberReads = [];
    }

    protected override async Task OnParametersSetAsync()
    {
        Guid campaignId = Id;
        CancellationToken ct = BeginLoad();
        if (_loadedCampaignId != campaignId)
        {
            _loadedCampaignId = campaignId;
            paidCurrentPage = unpaidCurrentPage = _loadedPaidPage = _loadedUnpaidPage = 1;
            paidTotalPages = unpaidTotalPages = 1;
            paidTotalCount = unpaidTotalCount = 0;
            PaidMemberReads = [];
            UnpaidMemberReads = [];
            TotalCount = 0;
            Campaign = new();
            searchPaidLastName = searchUnpaidLastName = string.Empty;
            hasLoadedMembers = hasLoadError = false;
            _retryLoad = null;
        }
        try
        {
            AuthenticationState authState = await AuthStateProvider.GetAuthenticationStateAsync();
            ct.ThrowIfCancellationRequested();
            ClaimsPrincipal user = authState.User;
            string? isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
            isAdminFromClaim = !string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out bool parsedFlag)
                ? parsedFlag
                : user.IsInRole("Admin") || user.Claims.Any(c =>
                    string.Equals(c.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase));

            CampaignReadDto campaign = await ContributionPurposeService.GetCampaignByIdAsync(campaignId);
            ct.ThrowIfCancellationRequested();
            Campaign = campaign;
            await LoadMembersAsync(campaignId, ct, false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // expected when navigation/parameters change quickly; swallow
        }
        catch (Exception)
        {
            if (!ct.IsCancellationRequested)
            {
                paidCurrentPage = _loadedPaidPage;
                unpaidCurrentPage = _loadedUnpaidPage;
                paidPageSize = _loadedPaidPageSize;
                unpaidPageSize = _loadedUnpaidPageSize;
                hasLoadError = true;
                _retryLoad = OnParametersSetAsync;
                Logger.LogWarning("Unable to load campaign details.");
            }
        }
        finally
        {
            EndLoad(ct);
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

        List<MemberRead> paidList = new List<MemberRead>();
        List<MemberRead> unpaidList = new List<MemberRead>();

        foreach (MemberRead member in allMembers)
        {
            List<ContributionReadDto?> campaignMemberships = member.Memberships?
                .Where(c => c != null && c.CampaignId == campaignId)
                .ToList() ?? [];

            List<ContributionReadDto?> paidEntries = campaignMemberships
                .Where(c => c != null
                            && c.PaymentStatus == PaymentStatus.Paid
                            && (c?.Amount ?? 0) != 0)
                .ToList() ?? [];

            string? maskedTelephone = MaskTelephone(member.Telephone, isAdminFromClaim);

            if (paidEntries.Count > 0)
            {
                MemberRead paidMember = new MemberRead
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
            List<ContributionReadDto?> unpaidEntries = campaignMemberships
                .Where(c => c != null && c.PaymentStatus == PaymentStatus.Unpaid)
                .ToList() ?? [];

            // If the member has no entries for this campaign at all, create a synthetic unpaid entry
            // with the campaign's expected contribution amount
            if (unpaidEntries.Count == 0)
            {
                ContributionReadDto syntheticUnpaid = new ContributionReadDto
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
                foreach (ContributionReadDto? unpaidEntry in unpaidEntries)
                {
                    if (unpaidEntry != null && (unpaidEntry.Amount == 0 || unpaidEntry.Amount == null))
                    {
                        unpaidEntry.Amount = (long)campaignAmount;
                    }
                }
            }

            MemberRead unpaidMember = new MemberRead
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
        int totalMembers = paidTotalCount + unpaidTotalCount;
        if (totalMembers == 0) return 0;

        return (int)Math.Round((double)paidTotalCount / totalMembers * 100);
    }

    // Pagination methods for Paid Members
    protected async Task PaidNextPage()
    {
        if (!isLoadingPaid && paidCurrentPage < paidTotalPages)
        {
            paidCurrentPage++;
            await ReloadDataAsync();
        }
    }

    protected async Task PaidPreviousPage()
    {
        if (!isLoadingPaid && paidCurrentPage > 1)
        {
            paidCurrentPage--;
            await ReloadDataAsync();
        }
    }

    protected async Task PaidGoToPage(int page)
    {
        if (!isLoadingPaid && page >= 1 && page <= paidTotalPages && page != paidCurrentPage)
        {
            paidCurrentPage = page;
            await ReloadDataAsync();
        }
    }

    protected async Task HandlePaidPageSizeChange(ChangeEventArgs e)
    {
        if (!isLoadingPaid && int.TryParse(e.Value?.ToString(), out int newSize) && newSize >= 1 && newSize <= 100)
        {
            paidPageSize = newSize;
            paidCurrentPage = 1; // Reset to first page
            await ReloadDataAsync();
        }
    }

    // Pagination methods for Unpaid Members
    protected async Task UnpaidNextPage()
    {
        if (!isLoadingUnpaid && unpaidCurrentPage < unpaidTotalPages)
        {
            unpaidCurrentPage++;
            await ReloadDataAsync();
        }
    }

    protected async Task UnpaidPreviousPage()
    {
        if (!isLoadingUnpaid && unpaidCurrentPage > 1)
        {
            unpaidCurrentPage--;
            await ReloadDataAsync();
        }
    }

    protected async Task UnpaidGoToPage(int page)
    {
        if (!isLoadingUnpaid && page >= 1 && page <= unpaidTotalPages && page != unpaidCurrentPage)
        {
            unpaidCurrentPage = page;
            await ReloadDataAsync();
        }
    }

    protected async Task HandleUnpaidPageSizeChange(ChangeEventArgs e)
    {
        if (!isLoadingUnpaid && int.TryParse(e.Value?.ToString(), out int newSize) && newSize >= 1 && newSize <= 100)
        {
            unpaidPageSize = newSize;
            unpaidCurrentPage = 1; // Reset to first page
            await ReloadDataAsync();
        }
    }

    private async Task ReloadDataAsync(bool bypassCache = false)
    {
        Guid campaignId = Id;
        int requestedPaidPage = paidCurrentPage, requestedUnpaidPage = unpaidCurrentPage;
        int requestedPaidSize = paidPageSize, requestedUnpaidSize = unpaidPageSize;
        CancellationToken ct = BeginLoad();
        try
        {
            await LoadMembersAsync(campaignId, ct, bypassCache);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // A newer request or disposal superseded this one.
        }
        catch (Exception)
        {
            if (!ct.IsCancellationRequested)
            {
                paidCurrentPage = _loadedPaidPage;
                unpaidCurrentPage = _loadedUnpaidPage;
                paidPageSize = _loadedPaidPageSize;
                unpaidPageSize = _loadedUnpaidPageSize;
                hasLoadError = true;
                _retryLoad = async () =>
                {
                    paidCurrentPage = requestedPaidPage;
                    unpaidCurrentPage = requestedUnpaidPage;
                    paidPageSize = requestedPaidSize;
                    unpaidPageSize = requestedUnpaidSize;
                    await ReloadDataAsync(bypassCache);
                };
                Logger.LogWarning("Unable to reload campaign members.");
            }
        }
        finally
        {
            EndLoad(ct);
        }
    }

    protected Task RetryLoadAsync() => _retryLoad?.Invoke() ?? Task.CompletedTask;

    private CancellationToken BeginLoad()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        isLoadingPaid = isLoadingUnpaid = true;
        return _cts.Token;
    }

    private void EndLoad(CancellationToken ct)
    {
        if (!ct.IsCancellationRequested)
        {
            isLoadingPaid = isLoadingUnpaid = false;
        }
    }

    private async Task LoadMembersAsync(Guid campaignId, CancellationToken ct, bool bypassCache)
    {
        int paidPage = paidCurrentPage;
        int unpaidPage = unpaidCurrentPage;
        CampaignMembersResponse response = await MemberService.GetCampaignMembersAsync(
            campaignId, paidPage, paidPageSize, unpaidPage, unpaidPageSize, bypassCache);
        ct.ThrowIfCancellationRequested();

        // A payment may remove the final member from a page. Refetch valid pages.
        int validPaidPage = Math.Min(paidPage, Math.Max(1, response.PaidTotalPages));
        int validUnpaidPage = Math.Min(unpaidPage, Math.Max(1, response.UnpaidTotalPages));
        if (validPaidPage != paidPage || validUnpaidPage != unpaidPage)
        {
            response = await MemberService.GetCampaignMembersAsync(
                campaignId, validPaidPage, paidPageSize, validUnpaidPage, unpaidPageSize, bypassCache);
            ct.ThrowIfCancellationRequested();
        }

        paidCurrentPage = _loadedPaidPage = validPaidPage;
        unpaidCurrentPage = _loadedUnpaidPage = validUnpaidPage;
        _loadedPaidPageSize = paidPageSize;
        _loadedUnpaidPageSize = unpaidPageSize;
        PaidMemberReads = response.PaidMembers?.ToList() ?? [];
        UnpaidMemberReads = response.UnpaidMembers?.ToList() ?? [];
        TotalCount = response.TotalAmount;
        paidTotalCount = response.PaidTotalCount;
        paidTotalPages = Math.Max(1, response.PaidTotalPages);
        unpaidTotalCount = response.UnpaidTotalCount;
        unpaidTotalPages = Math.Max(1, response.UnpaidTotalPages);
        hasLoadedMembers = true;
        hasLoadError = false;
        _retryLoad = null;
    }

    public async ValueTask DisposeAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        GC.SuppressFinalize(this);
        await Task.CompletedTask;
    }

    protected void CloseConfirmModal()
    {
        showConfirmModal = false;           // Hide modal
        confirmModalMember = null;          // Clear member reference
        confirmModalCampaignKey = null;     // Clear campaign reference
        validationMessage = null;           // Clear any validation errors
    }

    protected void ShowConfirmModalForMember(MemberRead member, Guid campaignId)
    {
        if (!isAdminFromClaim)
        {
            NavigationManager.NavigateTo("/accessdenied", replace: true);
            return;
        }

        ContributionReadDto? membership = member.Memberships?.FirstOrDefault(m => m.CampaignId == campaignId);

        decimal amountInPounds = Campaign.ClaimType == ClaimType.Event
            ? Campaign.Amount ?? 0
            : membership?.Amount ?? Campaign.Amount ?? 0;
        amountInput = amountInPounds;

        confirmModalMember = member;
        confirmModalCampaignKey = campaignId;
        showConfirmModal = true;
    }

    protected async Task ConfirmModalYes()
    {
        // 1. Validate amount
        if (amountInput <= 0)
        {
            validationMessage = "Amount must be greater than zero.";
            return;
        }

        // 2. Close the modal
        showConfirmModal = false;

        // 3. Process payment if member and campaign are set
        if (confirmModalMember != null && confirmModalCampaignKey.HasValue)
        {
            await MarkContributionAsPaidAsync(confirmModalMember, confirmModalCampaignKey.Value, amountInput);
        }

        // 4. Clean up state
        confirmModalMember = null;
        confirmModalCampaignKey = null;
        validationMessage = null;
    }

    protected async Task MarkContributionAsPaidAsync(MemberRead member, Guid campaignId, decimal amountInPounds)
    {
        paymentError = null;
        try
        {
            Console.WriteLine($"🔵 START: Marking payment for {member.FirstName} {member.LastName}");
            
            ContributionReadDto? membership = member.Memberships?
                .FirstOrDefault(mc => mc.CampaignId == campaignId);

            // Convert amount from pounds to pence for database storage
            long amountInPence = (long)(amountInPounds * 100);

            // Check if this is a synthetic entry (Guid.Empty) or no entry at all
            if (membership == null || membership.Id == Guid.Empty)
            {
                Console.WriteLine($"🟡 Creating NEW contribution record (synthetic or null)");

                ContributionReadDto newMembership = new ContributionReadDto
                {
                    Id = Guid.NewGuid(),
                    CampaignId = campaignId,
                    MemberId = member.Id,
                    MemberName = $"{member.FirstName} {member.LastName}",
                    Amount = amountInPence,
                    PaymentStatus = PaymentStatus.Paid,
                    DateOfContribution = DateTime.Today
                };

                Console.WriteLine($"🟢 Step 1: Creating NEW contribution (ID: {newMembership.Id}, Amount: {amountInPence})");
                
                await MemberService.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto
                {
                    ContributionId = newMembership.Id,
                    MemberId = member.Id,
                    CampaignId = campaignId,
                    PaymentStatus = newMembership.PaymentStatus,
                    Amount = newMembership.Amount,
                    Currency = "GBP",
                    DateOfContribution = newMembership.DateOfContribution ?? DateTime.Today
                });
            }
            else
            {
                Console.WriteLine($"🟡 Updating EXISTING contribution {membership.Id}");

                Console.WriteLine($"🟢 Step 1: Updating contribution status (ID: {membership.Id}, Amount: {amountInPence})");
                
                await MemberService.UpdateContributionStatusAsync(new UpdateUnpaidMemberContributionStatusDto
                {
                    ContributionId = membership.Id,
                    MemberId = member.Id,
                    CampaignId = campaignId,
                    PaymentStatus = PaymentStatus.Paid,
                    Amount = amountInPence,
                    Currency = membership.Currency ?? "GBP",
                    DateOfContribution = DateTime.Today
                });
            }

            Console.WriteLine($"🟢 Step 2: Removing from unpaid log");
            
            await ContributionPurposeService.RemoveUnpaidContributionLogAsync(new UnpaidToRemoveDto
            {
                MemberId = member.Id,
                CampaignId = campaignId
            });

            Console.WriteLine($"🟢 Step 3: Reloading data with cache bypass");
            
            await ReloadDataAsync(bypassCache: true);

            Console.WriteLine($"🟢 Step 4: Reload complete. Paid: {PaidMemberReads.Count}, Unpaid: {UnpaidMemberReads.Count}");
            
            Logger.LogInformation("Contribution marked as paid for member {MemberId} in campaign {CampaignId} - Amount: £{Amount}",
                member.Id, campaignId, amountInPounds);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"🔴 ERROR: {ex.Message}");
            Logger.LogError(ex, "Error marking contribution as paid for member {MemberId}", member.Id);
            paymentError = "Payment could not be confirmed. Refresh the campaign before retrying.";
        }
    }

    protected string? paymentError;
}
