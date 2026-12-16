namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Describes one grantable capability and its sub-areas for API consumers.</summary>
    public sealed class AgentCapabilityDescriptor
    {
        /// <summary>Initializes a new capability descriptor.</summary>
        /// <param name="key">The stable key used in persistence and the API.</param>
        /// <param name="name">The customer-facing name.</param>
        /// <param name="description">The customer-facing description.</param>
        /// <param name="subAreas">The capability's grantable sub-areas.</param>
        public AgentCapabilityDescriptor(
            string key,
            string name,
            string description,
            IReadOnlyList<AgentSubAreaDescriptor> subAreas)
        {
            Key = key;
            Name = name;
            Description = description;
            SubAreas = subAreas;
        }

        /// <summary>Gets the stable capability key (for example <c>crafts</c>).</summary>
        public string Key { get; }

        /// <summary>Gets the customer-facing capability name.</summary>
        public string Name { get; }

        /// <summary>Gets the customer-facing capability description.</summary>
        public string Description { get; }

        /// <summary>Gets the capability's grantable sub-areas.</summary>
        public IReadOnlyList<AgentSubAreaDescriptor> SubAreas { get; }
    }
}
