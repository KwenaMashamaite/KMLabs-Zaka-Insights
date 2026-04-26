namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record GoogleAuthProfile(
        string Subject,
        string Email,
        string GivenName,
        string FamilyName);
}
