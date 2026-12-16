namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Transactions permission keys and the operations actually supported by Financial Chat.</summary>
    public static class TransactionsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "transactions";

        /// <summary>The Activity sub-area key.</summary>
        public const string Activity = "activity";

        /// <summary>Editable splits of imported transactions.</summary>
        public const string Splits = "splits";

        /// <summary>The Categories sub-area key.</summary>
        public const string Categories = "categories";

        /// <summary>The Rules sub-area key.</summary>
        public const string Rules = "rules";

        /// <summary>Stable operation keys for Transactions tools.</summary>
        internal static class Operations
        {
            public const string ActivityList = "list";
            public const string ActivitySummaries = "summaries";
            public const string RenameTransaction = "renameTransaction";
            public const string SetDescription = "setDescription";
            public const string ClearDescription = "clearDescription";
            public const string SetCategory = "setCategory";
            public const string ClearCategory = "clearCategory";
            public const string CreateSplit = "createSplit";
            public const string UpdateSplit = "updateSplit";
            public const string RevertSplit = "revertSplit";
            public const string CategoriesView = "view";
            public const string CategoriesCustom = "custom";
            public const string CategoriesRules = "rules";
            public const string CategoriesTransactions = "transactions";

            /// <summary>Creates one shared custom category.</summary>
            public const string CreateCustomCategory = "createCustomCategory";

            /// <summary>Renames one shared custom category.</summary>
            public const string UpdateCustomCategory = "updateCustomCategory";

            /// <summary>Deletes one shared custom category.</summary>
            public const string DeleteCustomCategory = "deleteCustomCategory";
            public const string RulesOverrideHistory = "override-history";
            public const string RulesOverride = "override";
            public const string RulesNames = "names";
            public const string RulesTransfers = "transfers";
            public const string RulesSystemTransfers = "system-transfers";
            public const string CreateTransferRule = "createTransferRule";
            public const string UpdateTransferRule = "updateTransferRule";
            public const string DeleteTransferRule = "deleteTransferRule";
            public const string UpdateNameRule = "updateNameRule";
            public const string DeleteNameRule = "deleteNameRule";
            public const string DeleteCategoryOverrideRule = "deleteCategoryOverrideRule";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Transactions",
                "Read transactions and propose supported changes to individual owned records.",
                [
                    new AgentSubAreaDescriptor(
                        Activity,
                        "Activity",
                        "Allow Financial Chat to read activity.",
                        [
                            Read(Operations.ActivityList, "Imported transactions", "Read imported transactions from the signed-in account."),
                            Read(Operations.ActivitySummaries, "Transaction summaries", "Read transaction summaries from the signed-in account."),
                            Write(Operations.RenameTransaction, "Rename one transaction", "Change the display name for only the selected record."),
                            Write(Operations.SetDescription, "Set one description override", "Change one imported transaction’s displayed description."),
                            Write(Operations.ClearDescription, "Clear one description override", "Restore one original transaction description."),
                            Write(Operations.SetCategory, "Set one category override", "Change the category for only the selected record."),
                            Write(Operations.ClearCategory, "Clear one category override", "Restore one original transaction category.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Splits,
                        "Splits",
                        "Create, edit or revert splits without deleting the imported bank record.",
                        [
                            Write(Operations.CreateSplit, "Create a transaction split", "Split the exact imported transaction into approved allocations."),
                            Write(Operations.UpdateSplit, "Edit a split part", "Update the exact split part without changing the imported record."),
                            Write(Operations.RevertSplit, "Revert a transaction split", "Remove the reviewed split parts and restore the imported transaction to reporting.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Categories,
                        "Categories",
                        "Read categories and propose changes to owned custom categories.",
                        [
                            Read(Operations.CategoriesView, "Category hierarchy and rules", "Read category hierarchy and rules from the signed-in account."),
                            Read(Operations.CategoriesCustom, "Custom categories", "Read custom categories from the signed-in account."),
                            Read(Operations.CategoriesRules, "Effective category rules", "Read effective category rules from the signed-in account."),
                            Read(Operations.CategoriesTransactions, "Transactions assigned to a category", "Read transactions assigned to a category from the signed-in account."),
                            Write(Operations.CreateCustomCategory, "Create a custom category", "Create a shared transaction category for the signed-in account."),
                            Write(Operations.UpdateCustomCategory, "Rename a custom category", "Rename one owned custom category and preserve its existing assignments."),
                            Write(Operations.DeleteCustomCategory, "Delete a custom category", "Delete one owned custom category and clear its existing category overrides.")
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
                            Read(Operations.RulesSystemTransfers, "System transfer rules", "Read system transfer rules from the signed-in account."),
                            Write(Operations.CreateTransferRule, "Create a custom transfer rule", "Match future transactions using two owned examples."),
                            Write(Operations.UpdateTransferRule, "Update a custom transfer rule", "Edit one future-only custom transfer rule."),
                            Write(Operations.DeleteTransferRule, "Delete a custom transfer rule", "Remove one future-only custom rule."),
                            Write(Operations.UpdateNameRule, "Update a transaction name rule", "Edit a rule attached to one transaction without retroactive bulk changes."),
                            Write(Operations.DeleteNameRule, "Delete a transaction name rule", "Remove one transaction-specific name rule."),
                            Write(Operations.DeleteCategoryOverrideRule, "Delete a category override rule", "Remove one future-only category override rule.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Write(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Write);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
