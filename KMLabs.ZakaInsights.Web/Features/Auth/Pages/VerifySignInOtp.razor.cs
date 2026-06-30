using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Auth.Pages
{
    public partial class VerifySignInOtp
    {
        [SupplyParameterFromQuery(Name = "error")]
        public string? Error { get; set; }

        [SupplyParameterFromQuery(Name = "maskedEmail")]
        public string? MaskedEmail { get; set; }

        [SupplyParameterFromQuery(Name = "returnUrl")]
        public string? ReturnUrl { get; set; }

        [SupplyParameterFromQuery(Name = "expiresAt")]
        public long ExpiresAtUnixSeconds { get; set; }

        [SupplyParameterFromQuery(Name = "codeLength")]
        public int CodeLength { get; set; } = 6;

        private int ExpectedCodeLength => CodeLength <= 0 ? 6 : CodeLength;

        private string CodePattern => $"[0-9]{{{ExpectedCodeLength}}}";
    }
}
