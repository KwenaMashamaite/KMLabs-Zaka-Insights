namespace KMLabs.ZakaInsights.Agents.Options
{
    /// <summary>
    /// Configures whether AI conversation history uses durable database storage and how often
    /// expired persistent conversations are removed.
    /// </summary>
    public sealed class ChatHistoryOptions
    {
        /// <summary>
        /// Gets the configuration section containing chat history persistence options.
        /// </summary>
        public const string SectionName = "ChatHistory";

        /// <summary>
        /// Gets or sets whether conversations use durable database storage instead of process-local memory.
        /// </summary>
        public bool PersistentStorageEnabled { get; set; }

        /// <summary>
        /// Gets or sets how often the background cleanup enforces user retention settings.
        /// This value is ignored when persistent storage is disabled.
        /// </summary>
        public TimeSpan CleanupInterval { get; set; }
    }
}
