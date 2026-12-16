namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Describes one independently grantable operation within an agent permission sub-area.</summary>
    public sealed class AgentOperationDescriptor
    {
        /// <summary>Initializes a new operation descriptor.</summary>
        /// <param name="key">The stable key used in persistence and the API.</param>
        /// <param name="name">The customer-facing operation name.</param>
        /// <param name="description">The customer-facing purpose of the operation.</param>
        /// <param name="kind">Whether the operation reads or writes data.</param>
        public AgentOperationDescriptor(
            string key,
            string name,
            string description,
            AgentPermissionKind kind)
        {
            Key = key;
            Name = name;
            Description = description;
            Kind = kind;
        }

        /// <summary>Gets the stable operation key.</summary>
        public string Key { get; }

        /// <summary>Gets the customer-facing operation name.</summary>
        public string Name { get; }

        /// <summary>Gets the customer-facing purpose of the operation.</summary>
        public string Description { get; }

        /// <summary>Gets whether the operation reads or writes data.</summary>
        public AgentPermissionKind Kind { get; }
    }
}
