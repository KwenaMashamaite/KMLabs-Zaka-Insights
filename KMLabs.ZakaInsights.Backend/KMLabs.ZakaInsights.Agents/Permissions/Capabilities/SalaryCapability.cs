namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Salary permission keys and the operations actually supported by Financial Chat.</summary>
    public static class SalaryCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "salary";

        /// <summary>The Payslips sub-area key.</summary>
        public const string Payslips = "payslips";

        /// <summary>Stable operation keys for Salary tools.</summary>
        internal static class Operations
        {
            public const string PayslipsList = "list";
            public const string PayslipsView = "view";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Salary",
                "Read supported salary information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        Payslips,
                        "Payslips",
                        "Allow Financial Chat to read payslips.",
                        [
                            Read(Operations.PayslipsList, "List and search payslips", "Read list and search payslips from the signed-in account."),
                            Read(Operations.PayslipsView, "Monthly payslip details", "Read monthly payslip details from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
