using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TogoleseSolidarity.Core.DTOs;

namespace TogoleseSolidarity.Web.Layout
{
    public class AuthModalComponent : ComponentBase
    {
        [Parameter]
        public MemberLoginRequest MemberLogin { get; set; } = new MemberLoginRequest();

        [Parameter]
        public bool IsProcessing { get; set; }

        [Parameter]
        public string? Error { get; set; }

        [Parameter]
        public bool IsVisible { get; set; }

        // support two-way bind for IsVisible
        [Parameter]
        public EventCallback<bool> IsVisibleChanged { get; set; }

        // Allow parent to handle form submission
        [Parameter]
        public EventCallback OnValidSubmit { get; set; }

        protected async Task HandleSubmitAsync()
        {
            // Forward submission to parent handler
            if (OnValidSubmit.HasDelegate)
            {
                await OnValidSubmit.InvokeAsync(null);
            }
        }

        protected async Task Close(MouseEventArgs args)
        {
            // update child state
            IsVisible = false;

            // notify parent (for @bind-IsVisible)
            if (IsVisibleChanged.HasDelegate)
            {
                await IsVisibleChanged.InvokeAsync(false);
            }

            StateHasChanged();
        }
    }
}
