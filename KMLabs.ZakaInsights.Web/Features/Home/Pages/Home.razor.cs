using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace KMLabs.ZakaInsights.Web.Features.Home.Pages
{
    public partial class Home
    {
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        protected override async Task OnInitializedAsync()
        {
            var authenticationState = await AuthenticationStateTask;

            if (authenticationState.User.Identity?.IsAuthenticated == true)
            {
                Navigation.NavigateTo("/insights", replace: true);
            }
        }
    }
}
