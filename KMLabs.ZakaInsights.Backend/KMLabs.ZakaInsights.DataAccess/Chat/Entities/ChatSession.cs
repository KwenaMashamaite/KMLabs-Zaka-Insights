namespace KMLabs.ZakaInsights.DataAccess.Chat.Entities
{
    using KMLabs.ZakaInsights.DataAccess.Security;

    /// <summary>
    /// Stores one user-owned AI conversation, its encrypted model-facing history,
    /// and its encrypted customer-visible transcript.
    /// </summary>
    public sealed class ChatSession
    {
        /// <summary>Gets or sets the opaque conversation identifier.</summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>Gets or sets the authenticated owner identifier.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-visible title.</summary>
        [Encrypted]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the encrypted JSON representation of the model-facing continuation history.
        /// </summary>
        [Encrypted]
        public string AgentHistoryJson { get; set; } = "[]";

        /// <summary>
        /// Gets or sets the encrypted JSON representation of the customer-visible structured transcript.
        /// </summary>
        [Encrypted]
        public string TranscriptJson { get; set; } = "[]";

        /// <summary>Gets or sets the encrypted model-only context checkpoint.</summary>
        [Encrypted]
        public string? ContextCheckpointJson { get; set; }

        /// <summary>Gets or sets the compare-and-set revision of the optional checkpoint.</summary>
        public long ContextCheckpointRevision { get; set; }

        /// <summary>Gets or sets the UTC creation time.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Gets or sets the UTC time of the latest activity used for ordering and retention expiry.
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}
