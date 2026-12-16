namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>One sub-area's current read and write grant alongside what the sub-area supports.</summary>
    public sealed class AgentSubAreaPermission
    {
        /// <summary>Gets or sets the stable sub-area key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing sub-area name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing sub-area description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the sub-area exposes any read operations.</summary>
        public bool SupportsRead { get; set; }

        /// <summary>Gets or sets whether the sub-area exposes any write operations.</summary>
        public bool SupportsWrite { get; set; }

        /// <summary>Gets or sets whether reads are currently granted.</summary>
        public bool CanRead { get; set; }

        /// <summary>Gets or sets whether writes are currently granted.</summary>
        public bool CanWrite { get; set; }

        /// <summary>Gets or sets the operation-level permission state in display order.</summary>
        public IReadOnlyList<AgentOperationPermission> Operations { get; set; } = [];
    }
}
