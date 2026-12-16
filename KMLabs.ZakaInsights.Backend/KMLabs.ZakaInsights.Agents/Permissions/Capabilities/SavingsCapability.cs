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
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Savings",
                "Read supported savings information from the account.",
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
                        "Allow Financial Chat to read goals and targets.",
                        [
                            Read(Operations.GoalsView, "Savings goals and allocations", "Read savings goals and allocations from the signed-in account."),
                            Read(Operations.GoalsHistory, "Historical savings goal balances", "Read historical savings goal balances from the signed-in account."),
                            Read(Operations.GoalsTargets, "Savings targets and progress", "Read savings targets and progress from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
