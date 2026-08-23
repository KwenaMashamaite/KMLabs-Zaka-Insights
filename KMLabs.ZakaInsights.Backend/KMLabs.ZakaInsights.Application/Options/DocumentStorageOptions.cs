namespace KMLabs.ZakaInsights.Application.Options
{
    /// <summary>
    /// Configures where application documents are stored.
    /// </summary>
    public sealed class DocumentStorageOptions
    {
        /// <summary>
        /// Gets the configuration section name.
        /// </summary>
        public const string SectionName = "DocumentStorage";

        /// <summary>
        /// Gets or sets the root folder used to store documents.
        /// </summary>
        public string RootPath { get; set; } = string.Empty;
    }
}
