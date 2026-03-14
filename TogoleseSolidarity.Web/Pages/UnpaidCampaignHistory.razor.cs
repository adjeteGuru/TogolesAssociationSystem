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

    private bool isAdminFromClaim = false;
    protected decimal TotalCount { get; private set; }
    protected override async Task OnInitializedAsync()
    {
        AuthenticationState authState = await AuthStateProvider.GetAuthenticationStateAsync();
        ClaimsPrincipal user = authState.User;

        var isAdminClaim = user.Claims.FirstOrDefault(c => string.Equals(c.Type, "isAdmin", StringComparison.OrdinalIgnoreCase))?.Value;
        if (!string.IsNullOrEmpty(isAdminClaim) && bool.TryParse(isAdminClaim, out var parsedFlag))
        {
            isAdminFromClaim = parsedFlag;
        }

        // Use optimized API endpoint for grouped unpaid members
        await LoadGroupedUnpaidMembersAsync();
    }

    private async Task LoadGroupedUnpaidMembersAsync(bool bypassCache = false)
    {
        isLoading = true;
        try
        {
            GroupedUnpaidMembers = await CampaignService.GetUnpaidMembersGroupedByCampaignAsync(
                searchLastName, 
                bypassCache, 
                currentPage, 
                pageSize);

            // Extract pagination metadata from first item (all have same pagination info)
            var firstItem = GroupedUnpaidMembers.FirstOrDefault();
            if (firstItem != null)
            {
                totalCampaigns = firstItem.TotalCampaigns;
                totalPages = firstItem.TotalPages;
                currentPage = firstItem.CurrentPage;
            }
        }
        catch
        {
            GroupedUnpaidMembers = [];
        }
        finally
        {
            isLoading = false;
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

    protected void ShowConfirmModalForMember(MemberRead member, Guid campaignKey)
    {
        if (!isAdminFromClaim)
        {
            Navigation.NavigateTo("/accessdenied", replace: true);
            return;
        }

        // Get campaign amount from the grouped data
        UnpaidMembersGroupedByCampaignResponse? group = GroupedUnpaidMembers.FirstOrDefault(g => g.CampaignId == campaignKey);
        var campaignAmount = group?.CampaignAmount ?? 0m;
        amountInput = campaignAmount;
        confirmModalMember = member;
        confirmModalCampaignKey = campaignKey;
        showConfirmModal = true;
    }

    protected async void OnSearchChanged(ChangeEventArgs e)
    {
        searchLastName = e.Value?.ToString() ?? string.Empty;
        currentPage = 1; // Reset to first page on search
        await LoadGroupedUnpaidMembersAsync();
        StateHasChanged();
    }

    protected async void ClearSearch()
    {
        searchLastName = string.Empty;
        currentPage = 1; // Reset to first page
        await LoadGroupedUnpaidMembersAsync();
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
        ContributionReadDto? membership = member.Memberships?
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

        // Reload the grouped data from server, bypassing cache to get fresh data
        await LoadGroupedUnpaidMembersAsync(bypassCache: true);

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

    // Pagination methods
    protected async Task NextPage()
    {
        if (currentPage < totalPages)
        {
            currentPage++;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task PreviousPage()
    {
        if (currentPage > 1)
        {
            currentPage--;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task GoToPage(int page)
    {
        if (page >= 1 && page <= totalPages && page != currentPage)
        {
            currentPage = page;
            await LoadGroupedUnpaidMembersAsync();
        }
    }

    protected async Task HandlePageSizeChange(ChangeEventArgs e)
    {
        if (int.TryParse(e.Value?.ToString(), out var newSize))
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
