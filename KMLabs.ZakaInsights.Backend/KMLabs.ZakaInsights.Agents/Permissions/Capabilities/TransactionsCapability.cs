namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Transactions permission keys and the operations actually supported by Financial Chat.</summary>
    public static class TransactionsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "transactions";

        /// <summary>The Activity sub-area key.</summary>
        public const string Activity = "activity";

        /// <summary>The Categories sub-area key.</summary>
        public const string Categories = "categories";

        /// <summary>The Rules sub-area key.</summary>
        public const string Rules = "rules";

        /// <summary>Stable operation keys for Transactions tools.</summary>
        internal static class Operations
        {
            public const string ActivityList = "list";
            public const string ActivitySummaries = "summaries";
            public const string CategoriesView = "view";
            public const string CategoriesCustom = "custom";
            public const string CategoriesRules = "rules";
            public const string CategoriesTransactions = "transactions";
            public const string RulesOverrideHistory = "override-history";
            public const string RulesOverride = "override";
            public const string RulesNames = "names";
            public const string RulesTransfers = "transfers";
            public const string RulesSystemTransfers = "system-transfers";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Transactions",
                "Read supported transactions information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Activity,
                        "Activity",
                        "Allow Financial Chat to read activity.",
                        [
                            Read(Operations.ActivityList, "Imported transactions", "Read imported transactions from the signed-in account."),
                            Read(Operations.ActivitySummaries, "Transaction summaries", "Read transaction summaries from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Categories,
                        "Categories",
                        "Allow Financial Chat to read categories.",
                        [
                            Read(Operations.CategoriesView, "Category hierarchy and rules", "Read category hierarchy and rules from the signed-in account."),
                            Read(Operations.CategoriesCustom, "Custom categories", "Read custom categories from the signed-in account."),
                            Read(Operations.CategoriesRules, "Effective category rules", "Read effective category rules from the signed-in account."),
                            Read(Operations.CategoriesTransactions, "Transactions assigned to a category", "Read transactions assigned to a category from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Rules,
                        "Rules",
                        "Allow Financial Chat to read rules.",
                        [
                            Read(Operations.RulesOverrideHistory, "Transaction override history", "Read transaction override history from the signed-in account."),
                            Read(Operations.RulesOverride, "Category override rules", "Read category override rules from the signed-in account."),
                            Read(Operations.RulesNames, "Transaction naming rules", "Read transaction naming rules from the signed-in account."),
                            Read(Operations.RulesTransfers, "Custom transfer rules", "Read custom transfer rules from the signed-in account."),
                            Read(Operations.RulesSystemTransfers, "System transfer rules", "Read system transfer rules from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
