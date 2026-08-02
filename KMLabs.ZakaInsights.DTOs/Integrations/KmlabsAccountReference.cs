namespace KMLabs.ZakaInsights.DTOs.Integrations
{
    using KMLabs.ZakaInsights.DTOs.Auth;

    /// <summary>
    /// Provides the verified ZakaInsights account identity used to establish an integration.
    /// </summary>
    /// <param name="AccountId">The ZakaInsights account identifier.</param>
    /// <param name="Email">The verified account email address.</param>
    /// <param name="Authorization">The short-lived user authorization granted to the trusted application.</param>
    public sealed record KmlabsAccountReference(
        string AccountId,
        string Email,
        AuthTokenResponse Authorization);
}
