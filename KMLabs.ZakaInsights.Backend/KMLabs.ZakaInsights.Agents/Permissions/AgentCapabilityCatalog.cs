using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;

namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>
    /// The authoritative catalog of AI assistant capabilities and their sub-areas. This is the single
    /// source of truth: tool providers tag their tools with the capability keys, persistence stores grants
    /// against them, and API consumers receive exactly what this catalog declares. Each capability
    /// defines itself (key, sub-areas, and labels) in its own class under <c>Capabilities</c>; this type
    /// only composes them in display order and offers lookups.
    /// </summary>
    public static class AgentCapabilityCatalog
    {
        /// <summary>Gets every capability descriptor in display order.</summary>
        public static IReadOnlyList<AgentCapabilityDescriptor> All { get; } =
        [
            TransactionsCapability.Describe(),
            BudgetsCapability.Describe(),
            SavingsCapability.Describe(),
            SalaryCapability.Describe(),
            AccountsCapability.Describe(),
            BenefitsCapability.Describe(),
            LoansCapability.Describe(),
            ReportsCapability.Describe()
        ];

        /// <summary>Finds a capability descriptor by key, or returns <see langword="null"/> when unknown.</summary>
        /// <param name="capabilityKey">The capability key to look up.</param>
        /// <returns>The descriptor, or <see langword="null"/>.</returns>
        public static AgentCapabilityDescriptor? FindCapability(string capabilityKey)
        {
            return All.FirstOrDefault(capability =>
                string.Equals(capability.Key, capabilityKey, StringComparison.Ordinal));
        }

        /// <summary>Finds a sub-area descriptor by capability and sub-area key, or returns <see langword="null"/>.</summary>
        /// <param name="capabilityKey">The owning capability key.</param>
        /// <param name="subAreaKey">The sub-area key to look up.</param>
        /// <returns>The descriptor, or <see langword="null"/>.</returns>
        public static AgentSubAreaDescriptor? FindSubArea(string capabilityKey, string subAreaKey)
        {
            return FindCapability(capabilityKey)?.SubAreas.FirstOrDefault(subArea =>
                string.Equals(subArea.Key, subAreaKey, StringComparison.Ordinal));
        }

        /// <summary>Finds an operation descriptor by its full permission path.</summary>
        /// <param name="capabilityKey">The owning capability key.</param>
        /// <param name="subAreaKey">The owning sub-area key.</param>
        /// <param name="operationKey">The stable operation key.</param>
        /// <returns>The descriptor, or <see langword="null"/>.</returns>
        public static AgentOperationDescriptor? FindOperation(
            string capabilityKey,
            string subAreaKey,
            string operationKey)
        {
            return FindSubArea(capabilityKey, subAreaKey)?.Operations.FirstOrDefault(operation =>
                string.Equals(operation.Key, operationKey, StringComparison.Ordinal));
        }
    }
}
