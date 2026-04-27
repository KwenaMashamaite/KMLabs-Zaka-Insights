namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record AuthProfile(
        string Id,
        string Name,
        string Surname,
        string Email,
        bool EmailVerified);
}
