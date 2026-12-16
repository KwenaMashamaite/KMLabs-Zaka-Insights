namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>One independently grantable operation and its resolved permission state.</summary>
    public sealed class AgentOperationPermission
    {
        /// <summary>Gets or sets the stable operation key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing operation name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the customer-facing operation description.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the operation reads or writes data.</summary>
        public string Kind { get; set; } = string.Empty;

        /// <summary>Gets or sets whether account-role policy supports this operation.</summary>
        public bool IsSupported { get; set; }

        /// <summary>Gets or sets the child grant, which defaults to allowed when not explicitly configured.</summary>
        public bool IsAllowed { get; set; }

        /// <summary>Gets or sets whether this operation has an explicit persisted setting.</summary>
        public bool IsConfigured { get; set; }

        /// <summary>Gets or sets whether the complete parent-and-child hierarchy currently permits it.</summary>
        public bool IsEffective { get; set; }
    }
}
