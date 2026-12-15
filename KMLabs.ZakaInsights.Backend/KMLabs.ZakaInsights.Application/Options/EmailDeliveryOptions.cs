namespace KMLabs.ZakaInsights.Application.Options
{
    /// <summary>
    /// Configures the email provider and sender details.
    /// </summary>
    public sealed class EmailDeliveryOptions
    {
        /// <summary>
        /// The configuration section name for email delivery.
        /// </summary>
        public const string SectionName = "Email";

        /// <summary>
        /// The configuration name of the Gmail SMTP provider.
        /// </summary>
        public const string Gmail = "Gmail";

        /// <summary>
        /// The configuration name of the Resend provider.
        /// </summary>
        public const string Resend = "Resend";

        /// <summary>
        /// Gets or sets the configured provider name. Defaults to Gmail.
        /// </summary>
        public string Provider { get; set; } = Gmail;

        /// <summary>
        /// Gets or sets the sender email address.
        /// </summary>
        public string FromAddress { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the sender display name.
        /// </summary>
        public string FromName { get; set; } = string.Empty;
    }
}
