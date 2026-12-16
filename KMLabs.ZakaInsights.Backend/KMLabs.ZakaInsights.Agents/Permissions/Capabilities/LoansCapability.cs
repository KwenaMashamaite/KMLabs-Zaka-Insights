namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Loans and credit permission keys and the operations actually supported by Financial Chat.</summary>
    public static class LoansCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "loans";

        /// <summary>The Debt and cards sub-area key.</summary>
        public const string Balances = "balances";

        /// <summary>Stable operation keys for Loans and credit tools.</summary>
        internal static class Operations
        {
            public const string BalancesOverview = "overview";
            public const string BalancesCards = "cards";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Loans and credit",
                "Read supported loans and credit information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Balances,
                        "Debt and cards",
                        "Allow Financial Chat to read debt and cards.",
                        [
                            Read(Operations.BalancesOverview, "Loan and debt overview", "Read loan and debt overview from the signed-in account."),
                            Read(Operations.BalancesCards, "Credit card amounts and limits", "Read credit card amounts and limits from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
