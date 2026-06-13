using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class Register
    {
        [Inject]
        private IConfiguration Configuration { get; set; } = default!;

        [Inject]
        private IJSRuntime Js { get; set; } = default!;

        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "email")]
        public string? Email { get; set; }

        private string? GoogleClientId => Configuration["Authentication:Google:ClientId"];

        private string? googleErrorMessage;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender || string.IsNullOrWhiteSpace(GoogleClientId))
            {
                return;
            }

            try
            {
                await Js.InvokeVoidAsync(
                    "zakaRenderGoogleSignIn",
                    GoogleClientId,
                    "register-google-id-token",
                    "register-google-auth-form",
                    "register-google-button",
                    "signup_with");
            }
            catch
            {
                googleErrorMessage = "Google sign-up is currently unavailable. Use email and password, or try again later.";
                StateHasChanged();
            }
        }
    }
}
