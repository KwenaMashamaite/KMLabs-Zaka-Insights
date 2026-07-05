using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class ResetPassword
    {
        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "email")]
        public string? Email { get; set; }

        [SupplyParameterFromQuery(Name = "requested")]
        public bool Requested { get; set; }
    }
}
