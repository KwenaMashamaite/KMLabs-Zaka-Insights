namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record AuthTokenResponse(
        string AccessToken,
        DateTime ExpiresAt,
        AuthProfile Profile);
}
