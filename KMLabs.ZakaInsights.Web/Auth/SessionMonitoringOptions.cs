namespace KMLabs.ZakaInsights.Web.Auth
{
    /// <summary>
    /// Configures client-side warnings for access-token expiry and inactivity.
    /// </summary>
    public sealed class SessionMonitoringOptions
    {
        /// <summary>
        /// Gets or sets how many seconds before access-token expiry the blocking warning appears.
        /// </summary>
        public int TokenExpiryWarningSeconds { get; set; } = 60;

        /// <summary>
        /// Gets or sets how many inactive minutes pass before the blocking inactivity warning appears.
        /// </summary>
        public int InactivityTimeoutMinutes { get; set; } = 5;

        /// <summary>
        /// Gets or sets how many seconds the inactivity warning counts down before sign-out.
        /// </summary>
        public int InactivitySignOutCountdownSeconds { get; set; } = 60;
    }
}
