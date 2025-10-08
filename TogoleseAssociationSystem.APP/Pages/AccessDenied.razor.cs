using Microsoft.AspNetCore.Components;

namespace TogoleseSolidarity.APP.Pages
{
    public class AccessDeniedComponent : ComponentBase
    {
        [Parameter]
        public string? Message { get; set; }
        protected string? AlertMessage { get; set; }

        [Parameter]
        public bool? IsAdmin { get; set; }

        [Inject]
        public NavigationManager Navigation { get; set; }
        //protected override void OnInitialized()
        //{
        //    AlertMessage = string.IsNullOrEmpty(Message) ? "You do not have permission to access this page." : Message;
        //}


        // The caller should pass the member's admin flag here (e.g., member.IsAdmin).

        protected override void OnInitialized()
        {
            // Only display this page when IsAdmin is explicitly false.
            // If IsAdmin is true or not provided (null), redirect away.
            if (IsAdmin != false)
            {
                Navigation.NavigateTo("/", true);
                return;
            }

            AlertMessage = string.IsNullOrEmpty(Message)
                ? "You do not have permission to access this page."
                : Message;
        }
    }
}
