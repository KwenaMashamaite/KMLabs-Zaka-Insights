namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record AuthProfile(
        string Id,
        string Name,
        string Surname,
        string Email,
        bool EmailVerified);
}
