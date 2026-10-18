namespace KMLabs.ZakaInsights.Agents.Options;

/// <summary>
/// Defines the fixed customer market used for externally researched financial context.
/// </summary>
public sealed class ExternalResearchOptions
{
    /// <summary>
    /// Gets the configuration section containing external research settings.
    /// </summary>
    public const string SectionName = "ExternalResearch";

    /// <summary>
    /// Gets or sets the country or regional market that all external research must use.
    /// </summary>
    public required string Market { get; set; }

    /// <summary>
    /// Gets or sets the ISO currency code used when presenting market values.
    /// </summary>
    public required string CurrencyCode { get; set; }
}
