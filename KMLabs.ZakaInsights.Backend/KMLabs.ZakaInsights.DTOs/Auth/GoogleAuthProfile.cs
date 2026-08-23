namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record GoogleAuthProfile(
        string Subject,
        string Email,
        string GivenName,
        string FamilyName);
}
