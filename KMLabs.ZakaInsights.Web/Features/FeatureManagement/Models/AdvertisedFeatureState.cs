namespace KMLabs.ZakaInsights.Web.Features.FeatureManagement.Models
{
    /// <summary>
    /// Represents a client-visible feature whose state may be absent from the response.
    /// </summary>
    /// <param name="Name">The advertised feature name.</param>
    /// <param name="Enabled">The configured state, or null when not reported.</param>
    internal sealed record AdvertisedFeatureState(string? Name, bool? Enabled);
}
