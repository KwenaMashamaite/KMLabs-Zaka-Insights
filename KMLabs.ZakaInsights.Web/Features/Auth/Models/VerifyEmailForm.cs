namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed class VerifyEmailForm
    {
        public string Email { get; set; } = string.Empty;

        public string Code { get; set; } = string.Empty;
    }
}
