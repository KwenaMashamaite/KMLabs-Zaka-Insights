namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Savings permission keys and the operations actually supported by Financial Chat.</summary>
    public static class SavingsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "savings";

        /// <summary>The Savings accounts sub-area key.</summary>
        public const string Accounts = "accounts";

        /// <summary>The Contributions and movements sub-area key.</summary>
        public const string Movement = "movement";

        /// <summary>The Goals and targets sub-area key.</summary>
        public const string Goals = "goals";

        /// <summary>Stable operation keys for Savings tools.</summary>
        internal static class Operations
        {
            public const string AccountsList = "list";
            public const string MovementContributions = "contributions";
            public const string MovementTransactions = "transactions";
            public const string GoalsView = "view";
            public const string GoalsHistory = "history";
            public const string GoalsTargets = "targets";
            public const string CreateGoal = "createGoal";
            public const string UpdateGoal = "updateGoal";
            public const string CreateTarget = "createTarget";
            public const string UpdateTarget = "updateTarget";
            public const string DeleteTarget = "deleteTarget";
            public const string CommitAllocation = "commitAllocation";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Savings",
                "Read savings information and propose supported changes to owned goals and targets.",
                [
                    new AgentSubAreaDescriptor(
                        Accounts,
                        "Savings accounts",
                        "Allow Financial Chat to read savings accounts.",
                        [
                            Read(Operations.AccountsList, "Savings accounts and balances", "Read savings accounts and balances from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Movement,
                        "Contributions and movements",
                        "Allow Financial Chat to read contributions and movements.",
                        [
                            Read(Operations.MovementContributions, "Savings contributions", "Read savings contributions from the signed-in account."),
                            Read(Operations.MovementTransactions, "Savings transactions and fees", "Read savings transactions and fees from the signed-in account.")
                        ]),
                    new AgentSubAreaDescriptor(
                        Goals,
                        "Goals and targets",
                        "Read goals and targets, and propose changes and manual allocations.",
                        [
                            Read(Operations.GoalsView, "Savings goals and allocations", "Read savings goals and allocations from the signed-in account."),
                            Read(Operations.GoalsHistory, "Historical savings goal balances", "Read historical savings goal balances from the signed-in account."),
                            Read(Operations.GoalsTargets, "Savings targets and progress", "Read savings targets and progress from the signed-in account."),
                            new AgentOperationDescriptor(Operations.CreateGoal, "Create a savings goal", "Create a goal for one exact eligible savings account.", AgentPermissionKind.Write),
                            new AgentOperationDescriptor(Operations.UpdateGoal, "Edit a savings goal", "Update the amount, name or dates on one active owned goal.", AgentPermissionKind.Write),
                            new AgentOperationDescriptor(Operations.CreateTarget, "Add a savings target", "Add one target to an active owned goal.", AgentPermissionKind.Write),
                            new AgentOperationDescriptor(Operations.UpdateTarget, "Edit a savings target", "Update one exact target on an active owned goal.", AgentPermissionKind.Write),
                            new AgentOperationDescriptor(Operations.DeleteTarget, "Delete a savings target", "Remove one target and its recorded allocation lines.", AgentPermissionKind.Write),
                            new AgentOperationDescriptor(Operations.CommitAllocation, "Commit a manual savings allocation", "Assign one exact amount of available savings balance to one target without moving funds.", AgentPermissionKind.Write)
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
