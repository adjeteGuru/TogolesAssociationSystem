using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Security.Claims;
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
    public IEnumerable<UnpaidMembersGroupedByCampaignResponse> GroupedUnpaidMembers { get; set; } = [];
    public IEnumerable<MemberRead> Members { get; set; } = Enumerable.Empty<MemberRead>();
    public IEnumerable<UnpaidContributionLogDto> UnpaidContributionLogDtos { get; set; } = Enumerable.Empty<UnpaidContributionLogDto>();
    public CampaignReadDto Campaign { get; set; } = new CampaignReadDto();
    public IEnumerable<CampaignReadDto> Campaigns { get; set; } = new List<CampaignReadDto>();

    [Inject]
    public IJSRuntime JSRuntime { get; set; } = default!;

    [Inject]
    public ILogger<UnpaidCampaignHistoryComponent> Logger { get; set; } = default!;

    // Track which member's input is visible and the entered amount
    protected (MemberRead member, Guid campaignKey)? showAmountInputFor;
    protected decimal amountInput = 0;
    protected bool showConfirmModal = false;
    protected MemberRead? confirmModalMember;
    protected Guid? confirmModalCampaignKey;

    // Search filter
    protected string searchLastName = string.Empty;

    // Pagination
    protected int currentPage = 1;
    protected int pageSize = 20;
    protected int totalPages = 1;
    protected int totalCampaigns = 0;

    // Loading state
    protected bool isLoading = true;
    private long loadVersion;
    protected bool historyLoadError;
    private long historyRequestVersion;
    private int displayedPage = 1;
    private int displayedPageSize = 20;
    private string displayedSearch = string.Empty;
    private Func<Task>? retryHistoryLoad;

    private bool isAdminFromClaim = false;
    protected bool IsAdmin => isAdminFromClaim;
    protected decimal TotalCount { get; private set; }
    protected override Task OnInitializedAsync() => RunHistoryLoad(InitializeAsync);

    private async Task InitializeAsync()
    {
        AuthenticationState authState = await AuthStateProvider.GetAuthenticationStateAsync();
        ClaimsPrincipal user = authState.User;

        string? isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out bool parsedFlag))
        {
            isAdminFromClaim = parsedFlag;
        }
        else
        {
            isAdminFromClaim = user.IsInRole("Admin") || user.Claims.Any(c =>
                string.Equals(c.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(c.Value, "Admin", StringComparison.OrdinalIgnoreCase));
        }

        // Use optimized API endpoint for grouped unpaid members
        await LoadGroupedUnpaidMembersAsync();
    }

    private async Task RunHistoryLoad(Func<Task> load)
    {
        var version = ++historyRequestVersion;
        try
        {
            await load();
            if (version != historyRequestVersion) return;
            displayedPage = currentPage;
            displayedPageSize = pageSize;
            displayedSearch = searchLastName;
            historyLoadError = false;
            retryHistoryLoad = null;
        }
        catch (Exception)
        {
            if (version != historyRequestVersion) return;
            currentPage = displayedPage;
            pageSize = displayedPageSize;
            searchLastName = displayedSearch;
            historyLoadError = true;
            retryHistoryLoad = () => RunHistoryLoad(load);
            Logger.LogWarning("Unable to load unpaid campaign history.");
        }
    }

    protected Task RetryHistoryLoad() => retryHistoryLoad?.Invoke() ?? Task.CompletedTask;
    protected Task SafeNextPage() => RunHistoryLoad(NextPage);
    protected Task SafePreviousPage() => RunHistoryLoad(PreviousPage);
    protected Task SafeGoToPage(int page) => RunHistoryLoad(() => GoToPage(page));
    protected Task SafeSearchChanged(ChangeEventArgs args)
    {
        var value = args.Value?.ToString();
        return RunHistoryLoad(() => OnSearchChanged(new ChangeEventArgs { Value = value }));
    }
    protected Task SafeClearSearch() => RunHistoryLoad(ClearSearch);
    protected Task SafePageSizeChange(ChangeEventArgs args)
    {
        var value = args.Value?.ToString();
        return RunHistoryLoad(() => HandlePageSizeChange(new ChangeEventArgs { Value = value }));
    }

    private async Task LoadGroupedUnpaidMembersAsync(bool bypassCache = false)
    {
        var version = ++loadVersion;
        var requestedSearch = searchLastName;
        var requestedPage = currentPage;
        var requestedPageSize = pageSize;
        isLoading = true;
        try
        {
            var groups = (await CampaignService.GetUnpaidMembersGroupedByCampaignAsync(
                requestedSearch,
                bypassCache,
                requestedPage,
                requestedPageSize)).ToList();

            if (version != loadVersion)
            {
                return;
            }

            // Empty responses have no pagination metadata, so a later page may
            // simply have disappeared as the number of campaigns decreased.
            if (groups.Count == 0 && requestedPage > 1)
            {
                groups = (await CampaignService.GetUnpaidMembersGroupedByCampaignAsync(
                    requestedSearch,
                    bypassCache,
                    1,
                    requestedPageSize)).ToList();

                if (version != loadVersion)
                {
                    return;
                }
            }

            GroupedUnpaidMembers = groups;

            // Extract pagination metadata from first item (all have same pagination info)
            var firstItem = GroupedUnpaidMembers.FirstOrDefault();
            if (firstItem != null)
            {
                totalCampaigns = firstItem.TotalCampaigns;
                totalPages = firstItem.TotalPages;
                currentPage = firstItem.CurrentPage;
            }
            else
            {
                totalCampaigns = 0;
                totalPages = 1;
                currentPage = 1;
            }
        }
        finally
        {
            if (version == loadVersion)
            {
                isLoading = false;
            }
        }
    }

    protected string GetCampaignName(UnpaidMembersGroupedByCampaignResponse group)
    {
        return group?.CampaignName ?? "Unknown";
    }

    protected decimal? GetCampaignAmount(UnpaidMembersGroupedByCampaignResponse group)
    {
        return group?.CampaignAmount ?? 0;
    }

    protected void ShowConfirmModalForMember(MemberRead member, Guid campaignId)
    {
        // 1. Admin Authorization Check
        if (!isAdminFromClaim)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }

        // 2. Get campaign amount from the grouped data (already in pounds)
        UnpaidMembersGroupedByCampaignResponse? group = GroupedUnpaidMembers.FirstOrDefault(g => g.CampaignId == campaignId);
        decimal campaignAmountInPounds = group?.CampaignAmount ?? 0m;
        amountInput = campaignAmountInPounds;

        // 3. Store member and campaign for confirmation
        confirmModalMember = member;
        confirmModalCampaignKey = campaignId;

        // 4. Show the modal
        showConfirmModal = true;
    }

    protected async Task OnSearchChanged(ChangeEventArgs e)
    {
        searchLastName = e.Value?.ToString() ?? string.Empty;
        currentPage = 1; // Reset to first page on search
        await LoadGroupedUnpaidMembersAsync();
    }

    protected async Task ClearSearch()
    {
        searchLastName = string.Empty;
        currentPage = 1; // Reset to first page
        await LoadGroupedUnpaidMembersAsync();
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

    protected async Task MarkContributionAsPaidAsync(MemberRead member, Guid campaignId, decimal amountInPounds)
    {
        try
        {
            ContributionReadDto? membership = member.Memberships?
                .FirstOrDefault(mc => mc.CampaignId == campaignId);

            // Convert amount from pounds to pence for database storage
            long amountInPence = (long)(amountInPounds * 100);

            if (membership == null)
            {
                membership = new ContributionReadDto
                {
                    Id = Guid.NewGuid(),
                    CampaignId = campaignId,
                    MemberId = member.Id,
                    MemberName = $"{member.FirstName} {member.LastName}",
                    Amount = amountInPence,  // Store in pence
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
                membership.Amount = amountInPence;  // Store in pence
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

            // Reload the grouped data from server, bypassing cache to get fresh data
            await LoadGroupedUnpaidMembersAsync(bypassCache: true);

            Logger.LogInformation("Contribution marked as paid for member {MemberId} in campaign {CampaignId} - Amount: £{Amount}", 
                member.Id, campaignId, amountInPounds);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error marking contribution as paid for member {MemberId}", member.Id);
        }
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

    // Pagination methods
    protected async Task NextPage()
    {
        if (!isLoading && currentPage < totalPages)
        {
            currentPage++;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task PreviousPage()
    {
        if (!isLoading && currentPage > 1)
        {
            currentPage--;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task GoToPage(int page)
    {
        if (!isLoading && page >= 1 && page <= totalPages && page != currentPage)
        {
            currentPage = page;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task HandlePageSizeChange(ChangeEventArgs e)
    {
        if (!isLoading && int.TryParse(e.Value?.ToString(), out int newSize) && newSize > 0 && newSize != pageSize)
        {
            pageSize = newSize;
            currentPage = 1; // Reset to first page
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    // Unsubscribe from AdminState changes to avoid memory leaks
    public void Dispose()
    {
        GC.SuppressFinalize(this);
    }
}
