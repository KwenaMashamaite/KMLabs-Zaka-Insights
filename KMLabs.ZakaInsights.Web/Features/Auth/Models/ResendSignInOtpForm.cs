namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed class ResendSignInOtpForm
    {
        public string? MaskedEmail { get; set; }

        public long ExpiresAt { get; set; }

        public int CodeLength { get; set; }

        public string? ReturnUrl { get; set; }
    }
}
