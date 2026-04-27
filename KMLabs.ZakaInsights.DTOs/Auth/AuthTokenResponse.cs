namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record AuthTokenResponse(
        string AccessToken,
        DateTime ExpiresAt,
        AuthProfile Profile);
}
