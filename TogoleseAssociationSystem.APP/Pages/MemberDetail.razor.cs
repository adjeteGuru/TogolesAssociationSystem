using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

// Pseudocode plan:
// 1. The issue is that OnParametersSetAsync is not called when navigating back (browser back button) to this component, so the latest data is not fetched.
// 2. To ensure the latest data is always loaded, override OnAfterRenderAsync and check if it's the first render or if the component is visible again.
// 3. Use a flag to avoid unnecessary reloads, and always fetch the latest member data when the component becomes visible or after navigation.
// 4. Optionally, use NavigationManager.LocationChanged to detect navigation events and reload data accordingly.

public class MemberDetailComponent : ComponentBase, IDisposable
{
    [Inject]
    public IMemberService MemberService { get; set; }

    [Inject]
    public NavigationManager Navigation { get; set; }

    [Inject]
    public IAlertService AlertService { get; set; }

    [Inject]
    public IJSRuntime JSRuntime { get; set; }

    [Parameter]
    public string AlertMessage { get; set; } = string.Empty;

    [Parameter]
    public Guid Id { get; set; }

    [Parameter]
    public bool IsAlertVisible { get; set; }

    [Parameter]
    public bool IsVisible { get; set; }

    public MemberRead? Member { get; set; }

    protected decimal TotalCount { get; private set; } = 0;

    protected bool isSubmitting = false;

    private bool _hasLoaded = false;

    protected override void OnInitialized()
    {
        InitializeMember();
        SubscribeToAlertService();
        Navigation.LocationChanged += OnLocationChanged;
    }

    private void InitializeMember()
    {
        Member = new MemberRead();
    }

    private void SubscribeToAlertService()
    {
        AlertService.OnAlert += HandleAlert;
    }

    protected override async Task OnParametersSetAsync()
    {
        await LoadMemberAsync();
    }

    private async Task LoadMemberAsync()
    {
        Member = await MemberService.GetMemberByIdAsync(Id);

        if (Member is not null)
        {
            // Filter memberships where Amount != 0 and not null
            Member.Memberships = Member.Memberships?
                .Where(x => x != null && x.Amount != 0)
                .ToList() ?? new List<MembershipContributionReadDto?>();

            CalculateTotalContributionByMember();
        }
        else
        {
            AlertMessage = DisplayAlert();
            ////Navigation.NavigateTo("/accessdenied");
        }
        StateHasChanged();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_hasLoaded)
        {
            _hasLoaded = true;
            await LoadMemberAsync();
        }
    }

    private async void OnLocationChanged(object? sender, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs e)
    {
        // Always reload member data when navigation occurs
        await LoadMemberAsync();
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void NavigateToAddContribution(Guid selectedMemberId)
    {
        Navigation.NavigateTo($"/membershipcreate/{selectedMemberId}/edit");
    }

    protected void NavigateToAddClaim(Guid selectedMemberId)
    {
        Navigation.NavigateTo($"/claimcreate/{selectedMemberId}/edit");
    }

    protected async Task UpdateMemberDetails(MemberRead member)
    {
        isSubmitting = true;

        if (Member == null || string.IsNullOrEmpty(Member.Title) || string.IsNullOrEmpty(Member.NextOfKin) || string.IsNullOrEmpty(Member.Telephone) || (string.IsNullOrEmpty(Member.FirstName) || string.IsNullOrEmpty(Member.LastName) || string.IsNullOrEmpty(Member.Email)))
        {
            isSubmitting = false;
            return;
        }

        var memberUpdateDto = new MemberUpdateDto
        {
            Id = member.Id,
            FirstName = member.FirstName,
            LastName = member.LastName,
            Title = member.Title,
            Telephone = member.Telephone,
            Address = member.Address,
            Postcode = member.Postcode,
            Email = member.Email,
            City = member.City,
            IsActive = member.IsActive,
            NextOfKin = member.NextOfKin,
            NextOfKinContact = member.NextOfKinContact,
            Relationship = member.Relationship
        };

        await MemberService.UpdateMemberDetails(memberUpdateDto);
        SetAlert($"{member.FirstName} {member.LastName} is updated successfully");

        isSubmitting = false;
        StateHasChanged();
    }

    public void SetAlert(string message)
    {
        AlertService.ShowAlert(message);
    }

    private void HandleAlert(string message)
    {
        IsAlertVisible = true;
        AlertMessage = message;
    }

    private string DisplayAlert()
    {
        if (AlertMessage.Contains("401 Unauthorized."))
        {
            return $"{AlertMessage}{AlertType.Warning}";
        }
        else if (AlertMessage.Contains("403 Forbidden."))
        {
            return $"{AlertMessage}{AlertType.Danger}";
        }
        return $"success {AlertType.Success}";
    }

    private void CalculateTotalContributionByMember()
    {
        TotalCount = Member.Memberships.Sum(m => m.Amount);
    }

    public void Dispose()
    {
        AlertService.OnAlert -= HandleAlert;
        Navigation.LocationChanged -= OnLocationChanged;
        GC.SuppressFinalize(this);
    }
}
