using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class CreateCampainComponent : ComponentBase
{
    [Inject]
    public NavigationManager Navigation { get; set; } = default!;

    [Inject]
    public IAlertService AlertService { get; set; } = default!;

    [Inject]
    public ICampaignService CampaignService { get; set; } = default!;

    [Inject]
    public IMemberService MemberService { get; set; } = default!;

    [Inject]
    public IJSRuntime? JSRuntime { get; set; }

    public string AlertMessage { get; set; } = string.Empty;
    public bool IsAlertVisible { get; set; }

    public bool IsVisible { get; set; }

    //public bool Edit { get; set; }

    public List<MemberRead> Members { get; set; } = new List<MemberRead>();

    public ContributionPurposeToAddDto ContributionPurposeToAdd { get; set; } = new();

    protected string SearchedFullName { get; set; } = string.Empty;

    protected bool isSubmitting = false;

    protected IEnumerable<MemberRead> FilteredMembers
    {
        get
        {
            return string.IsNullOrWhiteSpace(SearchedFullName)
            ? Members
            : Members.Where(m => !string.IsNullOrEmpty(m.FullName) &&
                                m.FullName.Contains(SearchedFullName, StringComparison.OrdinalIgnoreCase));
        }
    }

    protected override async Task OnInitializedAsync()
    {
        Members = new List<MemberRead>();
        SearchedFullName = string.Empty;

        try
        {
            var members = await MemberService.GetAllExistingMembersAsync();

            if (members is null)
            {
                Members = new List<MemberRead>();
            }
            else
            {
                Members = members
                    .Where(m => m != null)
                    .Select(m => m!)
                    .ToList();
            }
        }
        catch
        {
            Members = new List<MemberRead>();
        }

        Reset();
    }

    protected async Task Submit()
    {
        if (isSubmitting)
            return;

        isSubmitting = true;
        try
        {
            if (string.IsNullOrWhiteSpace(ContributionPurposeToAdd.FullName) &&
                !string.IsNullOrWhiteSpace(SearchedFullName))
            {
                var match = Members.FirstOrDefault(m => !string.IsNullOrEmpty(m.FullName) &&
                                                        m.FullName.Equals(SearchedFullName, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                    ContributionPurposeToAdd.FullName = match.FullName;
            }

            await CampaignService.CreateAsync(ContributionPurposeToAdd);

            AlertMessage = $"{ContributionPurposeToAdd.PurposeName} has been added successfully.";
            AlertService!.ShowAlert(AlertMessage);

            Reset();
            Navigation.NavigateTo("/contributionreport");
        }
        finally
        {
            isSubmitting = false;
        }
    }

    protected async Task NavigateToHome()
    {
        if (JSRuntime is not null)
        {
            await JSRuntime.InvokeVoidAsync("history.back");
        }
    }

    private void Reset()
    {
        ContributionPurposeToAdd = new ContributionPurposeToAddDto();
        isSubmitting = false;
        SearchedFullName = string.Empty;
        StateHasChanged();
    }
}
