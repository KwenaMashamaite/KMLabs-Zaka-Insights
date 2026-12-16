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
            public const string RenameAccount = "renameAccount";
            public const string UpdateUtilizationTarget = "updateUtilizationTarget";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Accounts",
                "Read imported accounts and propose supported changes to names and credit targets.",
                [
                    new AgentSubAreaDescriptor(
                        Portfolio,
                        "Portfolio",
                        "Read imported accounts and propose changes to display names.",
                        [
                            Read(Operations.PortfolioList, "Imported accounts and balances", "Read imported accounts and balances from the signed-in account."),
                            new AgentOperationDescriptor(Operations.RenameAccount, "Rename an imported account", "Change only the display name of one owned account.", AgentPermissionKind.Write)
                        ]),
                    new AgentSubAreaDescriptor(
                        Credit,
                        "Credit utilization",
                        "Read credit utilization and propose changes to credit targets.",
                        [
                            Read(Operations.CreditUtilization, "Credit utilization and targets", "Read credit utilization and targets from the signed-in account."),
                            new AgentOperationDescriptor(Operations.UpdateUtilizationTarget, "Change a credit utilization target", "Set one credit account’s analytical target above 0% and at most 100%.", AgentPermissionKind.Write)
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
