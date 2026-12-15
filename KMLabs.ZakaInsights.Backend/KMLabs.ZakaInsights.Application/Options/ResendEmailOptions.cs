namespace KMLabs.ZakaInsights.Application.Options
{
    /// <summary>
    /// Configures Resend API access for email delivery.
    /// </summary>
    public sealed class ResendEmailOptions
    {
        /// <summary>
        /// Gets or sets the API key used when Resend is the configured provider.
        /// </summary>
        public string ResendApiKey { get; set; } = string.Empty;
    }
}
