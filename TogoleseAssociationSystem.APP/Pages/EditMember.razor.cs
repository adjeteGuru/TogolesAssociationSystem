using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using TogoleseSolidarity.Core.DTOs;
using TogoleseSolidarity.Core.ServiceProvider.Interfaces;

namespace TogoleseSolidarity.APP.Pages;

public class EditMemberComponent : ComponentBase
{
    [Inject] public NavigationManager Navigation { get; set; } = null!;
    [Inject] public IMemberService MemberService { get; set; } = null!;
    [Inject] public IJSRuntime JSRuntime { get; set; } = null!;
    [Inject] public IAlertService AlertService { get; set; } = null!;
    [Parameter] public bool DisplayAlert { get; set; }
    [Parameter] public string AlertMessage { get; set; } = string.Empty;
    [Parameter] public bool IsVisible { get; set; }

    [Parameter]
    public EditContext? EditContext { get; set; }

    [Parameter]
    public MemberToAdd? Member { get; set; } = new MemberToAdd();

    protected async Task NavigateToHome()
    {
        await JSRuntime.InvokeVoidAsync("history.back");
    }

    protected async Task Submit()
    {
        if (Member == null) return;

        var newMember = await MemberService.CreateMemberAsync(Member);
        if (newMember?.Id == Guid.Empty)
        {
            return;
        }

        AlertMessage = $"{newMember.FirstName} {newMember.LastName}'s account is created successfully";
        AlertService.ShowAlert(AlertMessage);

        Reset();
        Navigation.NavigateTo($"/memberdetail/{newMember.Id}/edit");
    }

    private void Reset()
    {
        Member = new MemberToAdd();
        StateHasChanged();
    }
}
