namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed class VerifySignInOtpForm
    {
        public string Code { get; set; } = string.Empty;

        public string? MaskedEmail { get; set; }

        public long ExpiresAt { get; set; }

        public int CodeLength { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
