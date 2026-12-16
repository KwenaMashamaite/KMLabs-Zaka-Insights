namespace KMLabs.ZakaInsights.DataAccess.Chat.Entities
{
    /// <summary>
    /// Represents one account's read and write grant for a single AI assistant capability sub-area.
    /// A missing row is treated as read-only (the application default).
    /// </summary>
    public sealed class AgentToolPermission
    {
        /// <summary>Gets or sets the database identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the owning account identifier.</summary>
        public string OwnerUserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable capability key (for example <c>crafts</c>).</summary>
        public string CapabilityKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable sub-area key within the capability (for example <c>details</c>).</summary>
        public string SubAreaKey { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the assistant may read data within this sub-area.</summary>
        public bool CanRead { get; set; }

        /// <summary>Gets or sets whether the assistant may create, update, or delete within this sub-area.</summary>
        public bool CanWrite { get; set; }

        /// <summary>Gets or sets when the grant was last updated in UTC.</summary>
        public DateTime UpdatedAt { get; set; }
    }
}
