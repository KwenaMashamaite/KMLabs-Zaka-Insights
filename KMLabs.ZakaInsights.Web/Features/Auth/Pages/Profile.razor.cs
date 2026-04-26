using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class Profile
    {
        [Inject]
        private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

        [SupplyParameterFromQuery(Name = "saved")]
        public bool Saved { get; set; }

        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        protected string Name { get; private set; } = string.Empty;

        protected string Surname { get; private set; } = string.Empty;

        protected string Email { get; private set; } = string.Empty;

        protected override async Task OnInitializedAsync()
        {
            var state = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            var user = state.User;

            Name = user.FindFirstValue(ClaimTypes.GivenName) ?? string.Empty;
            Surname = user.FindFirstValue(ClaimTypes.Surname) ?? string.Empty;
            Email = user.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        }
    }
}
