namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed record GoogleTokenInfo(
        string sub,
        string email,
        string email_verified,
        string? given_name,
        string? family_name,
        string aud);
}
