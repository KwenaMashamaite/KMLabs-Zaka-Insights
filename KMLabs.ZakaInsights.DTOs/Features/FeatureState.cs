namespace KMLabs.ZakaInsights.DTOs.Features
{
    /// <summary>
    /// Describes the current availability of a client-visible application feature.
    /// </summary>
    /// <param name="Name">The stable feature name.</param>
    /// <param name="Enabled">Indicates whether the feature is currently enabled.</param>
    public sealed record FeatureState(string Name, bool Enabled);
}
