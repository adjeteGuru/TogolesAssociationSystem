using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace TogoleseSolidarity.Web.Pages
{
    public class AccessDeniedComponent : ComponentBase
    {
        [Parameter]
        public string? Message { get; set; }
        protected string? AlertMessage { get; set; }

        [Parameter]
        public bool? IsAdmin { get; set; }

        [Inject]
        public NavigationManager Navigation { get; set; } = null!;

        [Inject]
        public IJSRuntime JSRuntime { get; set; } = null!;

        protected override void OnInitialized()
        {
            AlertMessage = string.IsNullOrEmpty(Message)
                ? "You do not have permission to access this page or perform the action you are attempting."
                : Message;
        }

        protected async Task GoBackAsync()
        {
            try
            {
                // Attempt to go back in browser history.
                await JSRuntime.InvokeVoidAsync("eval", "history.back()");
            }
            catch
            {
                // Fallback: navigate to home if JS interop fails.
                Navigation.NavigateTo("/", true);
            }
        }
    }
}
