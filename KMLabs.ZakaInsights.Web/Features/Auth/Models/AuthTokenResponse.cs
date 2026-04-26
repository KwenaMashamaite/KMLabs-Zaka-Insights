namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record AuthTokenResponse(
        string AccessToken,
        DateTime ExpiresAt,
        AuthProfile Profile);
}
