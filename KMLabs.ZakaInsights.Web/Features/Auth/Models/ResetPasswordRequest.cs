namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record ResetPasswordRequest(string Email, string Code, string Password);
}
