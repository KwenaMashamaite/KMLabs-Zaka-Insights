namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Describes an additional capability permission required by one agent tool.</summary>
    public sealed class AgentToolPermissionRequirement
    {
        /// <summary>Initializes one additional permission requirement in the tool's capability.</summary>
        /// <param name="subAreaKey">The stable sub-area key.</param>
        /// <param name="operationKey">The stable operation key.</param>
        /// <param name="kind">The required read or write grant.</param>
        public AgentToolPermissionRequirement(
            string subAreaKey,
            string operationKey,
            AgentPermissionKind kind)
            : this(null, subAreaKey, operationKey, kind)
        {
        }

        /// <summary>Initializes one additional permission requirement.</summary>
        /// <param name="capabilityKey">The capability key, or <see langword="null"/> for the tool's capability.</param>
        /// <param name="subAreaKey">The stable sub-area key.</param>
        /// <param name="operationKey">The stable operation key.</param>
        /// <param name="kind">The required read or write grant.</param>
        public AgentToolPermissionRequirement(
            string? capabilityKey,
            string subAreaKey,
            string operationKey,
            AgentPermissionKind kind)
        {
            CapabilityKey = capabilityKey;
            SubAreaKey = subAreaKey;
            OperationKey = operationKey;
            Kind = kind;
        }

        /// <summary>Gets the additional capability key, or <see langword="null"/> for the tool's capability.</summary>
        public string? CapabilityKey { get; }

        /// <summary>Gets the stable sub-area key.</summary>
        public string SubAreaKey { get; }

        /// <summary>Gets the stable operation key.</summary>
        public string OperationKey { get; }

        /// <summary>Gets the required permission kind.</summary>
        public AgentPermissionKind Kind { get; }
    }
}
