namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Describes one grantable sub-area within a capability for API consumers.</summary>
    public sealed class AgentSubAreaDescriptor
    {
        /// <summary>Initializes a new sub-area descriptor.</summary>
        /// <param name="key">The stable key used in persistence and the API.</param>
        /// <param name="name">The customer-facing name.</param>
        /// <param name="description">The customer-facing description.</param>
        /// <param name="operations">The independently grantable operations in this sub-area.</param>
        public AgentSubAreaDescriptor(
            string key,
            string name,
            string description,
            IReadOnlyList<AgentOperationDescriptor> operations)
        {
            Key = key;
            Name = name;
            Description = description;
            Operations = operations;
        }

        /// <summary>Gets the stable sub-area key (for example <c>details</c>).</summary>
        public string Key { get; }

        /// <summary>Gets the customer-facing sub-area name.</summary>
        public string Name { get; }

        /// <summary>Gets the customer-facing sub-area description.</summary>
        public string Description { get; }

        /// <summary>Gets whether the sub-area exposes any read operations.</summary>
        public bool SupportsRead => Operations.Any(operation => operation.Kind == AgentPermissionKind.Read);

        /// <summary>Gets whether the sub-area exposes any write operations.</summary>
        public bool SupportsWrite => Operations.Any(operation => operation.Kind == AgentPermissionKind.Write);

        /// <summary>Gets the independently grantable operations in display order.</summary>
        public IReadOnlyList<AgentOperationDescriptor> Operations { get; }
    }
}
