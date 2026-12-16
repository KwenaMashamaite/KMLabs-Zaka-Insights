namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Budgets permission keys and the operations actually supported by Financial Chat.</summary>
    public static class BudgetsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "budgets";

        /// <summary>The Periods and totals sub-area key.</summary>
        public const string Periods = "periods";

        /// <summary>The Budget items sub-area key.</summary>
        public const string Items = "items";

        /// <summary>Stable operation keys for Budgets tools.</summary>
        internal static class Operations
        {
            public const string PeriodsView = "view";
            public const string ItemsView = "view";
            public const string PeriodsList = "list";
            public const string ItemsCompare = "compare";
            public const string PeriodsIncome = "income";
            public const string ItemsTransactions = "transactions";
            public const string CreateBudget = "createBudget";
            public const string UpdateBudget = "updateBudget";
            public const string CreateItem = "createItem";
            public const string UpdateItem = "updateItem";
            public const string DeleteItem = "deleteItem";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Budgets",
                "Read supported budgets information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Periods,
                        "Periods and totals",
                        "Allow Financial Chat to read periods and totals.",
                        [
                            Read(Operations.PeriodsView, "Budget totals", "Read budget totals from the signed-in account."),
                            Read(Operations.PeriodsList, "Budget periods", "Read budget periods from the signed-in account."),
                            Write(Operations.CreateBudget, "Create budgets", "Create a confirmed budget for one eligible month."),
                            Write(Operations.UpdateBudget, "Update budgets", "Update the amount or payday for one editable budget."),
                            Read(Operations.PeriodsIncome, "Payslip-backed budget proposal", "Read payslip-backed budget proposal from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Items,
                        "Budget items",
                        "Allow Financial Chat to read budget items.",
                        [
                            Write(Operations.CreateItem, "Create budget items", "Add an ordinary item to one editable budget period."),
                            Write(Operations.UpdateItem, "Update budget items", "Update an ordinary item without moving it to another budget."),
                            Write(Operations.DeleteItem, "Delete budget items", "Remove one ordinary item when existing budget rules allow it."),
                            Read(Operations.ItemsView, "Budget items and rules", "Read budget items and rules from the signed-in account."),
                            Read(Operations.ItemsCompare, "Item spending across periods", "Read item spending across periods from the signed-in account."),
                            Read(Operations.ItemsTransactions, "Transactions that contribute to a budget item", "Read transactions that contribute to a budget item from the signed-in account.")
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
