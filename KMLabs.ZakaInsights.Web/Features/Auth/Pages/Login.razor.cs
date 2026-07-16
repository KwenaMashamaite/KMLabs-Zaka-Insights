using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class Login
    {
        [Inject]
        private IConfiguration Configuration { get; set; } = default!;

        [Inject]
        private IJSRuntime Js { get; set; } = default!;

        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "email")]
        public string? Email { get; set; }

        [SupplyParameterFromQuery(Name = "returnUrl")]
        public string? ReturnUrl { get; set; }

        [SupplyParameterFromQuery(Name = "accountDeleted")]
        public bool AccountDeleted { get; set; }

        [SupplyParameterFromQuery(Name = "passwordReset")]
        public bool PasswordReset { get; set; }

        [SupplyParameterFromQuery(Name = "sessionExpired")]
        public bool SessionExpired { get; set; }

        /// <summary>
        /// Gets or sets whether the user was signed out after exceeding the inactivity limit.
        /// </summary>
        [SupplyParameterFromQuery(Name = "inactivityTimeout")]
        public bool InactivityTimeout { get; set; }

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
                    "login-google-id-token",
                    "login-google-auth-form",
                    "login-google-button",
                    "signin_with");
            }
            catch
            {
                googleErrorMessage = "Google sign-in is currently unavailable. Use email and password, or try again later.";
                StateHasChanged();
            }
        }
    }
}
