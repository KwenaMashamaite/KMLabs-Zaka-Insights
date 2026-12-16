namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Reports permission keys and the operations actually supported by Financial Chat.</summary>
    public static class ReportsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "reports";

        /// <summary>The Budget reports sub-area key.</summary>
        public const string Budget = "budget";

        /// <summary>Stable operation keys for Reports tools.</summary>
        internal static class Operations
        {
            public const string BudgetSummary = "summary";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Reports",
                "Read supported reports information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Budget,
                        "Budget reports",
                        "Allow Financial Chat to read budget reports.",
                        [
                            Read(Operations.BudgetSummary, "Budget reports and comparisons", "Read budget reports and comparisons from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
