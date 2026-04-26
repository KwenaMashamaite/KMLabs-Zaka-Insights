using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class Login
    {
        [Inject]
        private IConfiguration Configuration { get; set; } = default!;

        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "email")]
        public string? Email { get; set; }

        [SupplyParameterFromQuery(Name = "returnUrl")]
        public string? ReturnUrl { get; set; }

        [SupplyParameterFromQuery(Name = "accountDeleted")]
        public bool AccountDeleted { get; set; }

        private string? GoogleClientId => Configuration["Authentication:Google:ClientId"];
    }
}
