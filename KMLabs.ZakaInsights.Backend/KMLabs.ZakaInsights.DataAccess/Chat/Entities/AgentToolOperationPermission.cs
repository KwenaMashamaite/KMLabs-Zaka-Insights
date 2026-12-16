namespace KMLabs.ZakaInsights.DataAccess.Chat.Entities
{
    /// <summary>
    /// Represents one account's explicit grant or denial for an AI assistant operation. A missing row
    /// inherits the matching parent sub-area grant so existing permission settings retain their effect.
    /// </summary>
    public sealed class AgentToolOperationPermission
    {
        /// <summary>Gets or sets the database identifier.</summary>
        public int Id { get; set; }

        /// <summary>Gets or sets the owning account identifier.</summary>
        public string OwnerUserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable capability key.</summary>
        public string CapabilityKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable sub-area key.</summary>
        public string SubAreaKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the stable operation key.</summary>
        public string OperationKey { get; set; } = string.Empty;

        /// <summary>Gets or sets whether this operation is granted beneath its parent permission.</summary>
        public bool IsAllowed { get; set; }

        /// <summary>Gets or sets when the operation setting was last updated in UTC.</summary>
        public DateTime UpdatedAt { get; set; }
    }
}
