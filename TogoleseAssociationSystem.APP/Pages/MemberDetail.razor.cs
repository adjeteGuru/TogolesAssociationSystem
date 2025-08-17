using Abp.Web.Mvc.Alerts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class MemberDetailComponent : ComponentBase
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

    public MemberRead Member { get; set; }
    public EditContext? EditContext { get; set; }

    protected decimal TotalCount { get; private set; } = 0;

    protected override void OnInitialized()
    {
        InitializeMember();
        SubscribeToAlertService();
    }

    private void InitializeMember()
    {
        Member = new MemberRead();
        EditContext = new EditContext(Member);
    }

    private void SubscribeToAlertService()
    {
        AlertService.OnAlert += HandleAlert;
    }

    protected override async Task OnParametersSetAsync()
    {
        Member = await MemberService.GetMemberByIdAsync(Id);
        if (Member is not null)
        {
            CalculateTotalContributionByMember();
        }
        else
        {
            AlertMessage = DisplayAlert();
            Navigation.NavigateTo("/accessdenied");
        }
    }

    protected async Task GoBack() => await JSRuntime.InvokeVoidAsync("history.back");

    protected void NavigateToCreate() => Navigation.NavigateTo("/membercreate");

    protected void NavigateToAddContribution(Guid selectedMemberId) =>
        Navigation.NavigateTo($"/membershipcreate/{selectedMemberId}/edit");

    protected void NavigateToAddClaim(Guid selectedMemberId) =>
        Navigation.NavigateTo($"/claimcreate/{selectedMemberId}/edit");

    protected async Task UpdateMemberDetails(MemberRead member)
    {
        if (Member == null || string.IsNullOrEmpty(Member.Title) || string.IsNullOrEmpty(Member.NextOfKin) || string.IsNullOrEmpty(Member.Telephone) || (string.IsNullOrEmpty(Member.FirstName) || string.IsNullOrEmpty(Member.LastName) || string.IsNullOrEmpty(Member.Email)))
        {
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
            City = member.City,
            DateOfBirth = member.DateOfBirth,
            IsActive = member.IsActive,
            IsEligibleToClaim = member.IsEligibleToClaim,
            MembershipDate = member.MembershipDate,
            NextOfKin = member.NextOfKin,
            NextOfKinContact = member.NextOfKinContact,
            Relationship = member.Relationship,
            Memberships = null
        };

        await MemberService.UpdateMemberDetails(memberUpdateDto);
        SetAlert($"{member.FirstName} {member.LastName} is updated successfully");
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
    //private string DisplayAlert(string message)
    //{
    //    switch (message)  
    //    {
    //        case "401 Unauthorized.":
    //            return $"no access {AlertType.Warning}";
    //        case "403 Forbidden.":
    //            return $"no access {AlertType.Danger}";
    //        default:
    //            return $"success {AlertType.Success}";
    //    }
    //}

    private void CalculateTotalContributionByMember()
    {
        TotalCount = Member.Memberships.Sum(m => m.Amount);
    }

    public void UnsubscribeAlert()
    {
        AlertService.OnAlert -= HandleAlert;
    }
}
