namespace KMLabs.ZakaInsights.DTOs.Integrations
{
    /// <summary>
    /// Provides the verified ZakaInsights account identity used to establish an integration.
    /// </summary>
    /// <param name="AccountId">The ZakaInsights account identifier.</param>
    /// <param name="Email">The verified account email address.</param>
    public sealed record KmlabsAccountReference(string AccountId, string Email);
}
