namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>One capability's current permission state, including its derived access level.</summary>
    public sealed class AgentCapabilityPermission
    {
        /// <summary>Gets or sets the stable capability key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing capability name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing capability description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the access level derived from the sub-area grants.</summary>
        public string AccessLevel { get; set; } = string.Empty;

        /// <summary>Gets or sets the per-sub-area permission state.</summary>
        public IReadOnlyList<AgentSubAreaPermission> SubAreas { get; set; } = [];
    }
}
