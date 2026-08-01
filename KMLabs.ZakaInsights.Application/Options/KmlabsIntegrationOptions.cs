namespace KMLabs.ZakaInsights.Application.Options
{
    /// <summary>
    /// Configures trusted requests from other KMLabs applications.
    /// </summary>
    public sealed class KmlabsIntegrationOptions
    {
        /// <summary>Gets the configuration section name.</summary>
        public const string SectionName = "KmlabsIntegration";

        /// <summary>Gets or sets the shared integration key.</summary>
        public string ApiKey { get; set; } = string.Empty;
    }
}
