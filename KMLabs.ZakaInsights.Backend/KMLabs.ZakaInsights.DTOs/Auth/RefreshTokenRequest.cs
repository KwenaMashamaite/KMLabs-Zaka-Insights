namespace KMLabs.ZakaInsights.DTOs.Auth
{
    /// <summary>Supplies the current native credential for renewal or sign-out.</summary>
    /// <param name="RefreshToken">The opaque credential kept in secure device storage.</param>
    public sealed record RefreshTokenRequest(string? RefreshToken);
}
