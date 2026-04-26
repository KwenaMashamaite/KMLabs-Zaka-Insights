namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record AuthProfile(
        string Id,
        string Name,
        string Surname,
        string Email,
        bool EmailVerified);
}
