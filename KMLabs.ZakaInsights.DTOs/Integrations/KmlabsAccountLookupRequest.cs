namespace KMLabs.ZakaInsights.DTOs.Integrations
{
    /// <summary>
    /// Identifies the verified account requested by a trusted KMLabs application.
    /// </summary>
    /// <param name="Email">The email address shared by the KMLabs applications.</param>
    public sealed record KmlabsAccountLookupRequest(string Email);
}
