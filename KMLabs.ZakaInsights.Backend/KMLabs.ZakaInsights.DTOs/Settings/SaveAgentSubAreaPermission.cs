namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>The read and write grant to persist for one sub-area.</summary>
    public sealed class SaveAgentSubAreaPermission
    {
        /// <summary>Gets or sets the stable sub-area key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets whether reads are granted.</summary>
        public bool CanRead { get; set; }

        /// <summary>Gets or sets whether writes are granted.</summary>
        public bool CanWrite { get; set; }

        /// <summary>Gets or sets operation-level overrides supplied for this sub-area.</summary>
        public IReadOnlyList<SaveAgentOperationPermission> Operations { get; set; } = [];
    }
}
