using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class VerifyEmail
    {
        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "email")]
        public string? Email { get; set; }
    }
}
