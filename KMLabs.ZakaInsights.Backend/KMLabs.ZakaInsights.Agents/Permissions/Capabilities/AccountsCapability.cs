namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Accounts permission keys and the operations actually supported by Financial Chat.</summary>
    public static class AccountsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "accounts";

        /// <summary>The Portfolio sub-area key.</summary>
        public const string Portfolio = "portfolio";

        /// <summary>The Credit utilization sub-area key.</summary>
        public const string Credit = "credit";

        /// <summary>Stable operation keys for Accounts tools.</summary>
        internal static class Operations
        {
            public const string PortfolioList = "list";
            public const string CreditUtilization = "utilization";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Accounts",
                "Read supported accounts information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Portfolio,
                        "Portfolio",
                        "Allow Financial Chat to read portfolio.",
                        [
                            Read(Operations.PortfolioList, "Imported accounts and balances", "Read imported accounts and balances from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Credit,
                        "Credit utilization",
                        "Allow Financial Chat to read credit utilization.",
                        [
                            Read(Operations.CreditUtilization, "Credit utilization and targets", "Read credit utilization and targets from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
