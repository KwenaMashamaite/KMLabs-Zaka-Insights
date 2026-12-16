namespace KMLabs.ZakaInsights.Agents.Permissions.Capabilities
{
    /// <summary>Defines the stable Benefits permission keys and the operations actually supported by Financial Chat.</summary>
    public static class BenefitsCapability
    {
        /// <summary>The stable capability key.</summary>
        public const string Key = "benefits";

        /// <summary>The Petrol card sub-area key.</summary>
        public const string PetrolCard = "petrol-card";

        /// <summary>Stable operation keys for Benefits tools.</summary>
        internal static class Operations
        {
            public const string PetrolCardRead = "read";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Benefits",
                "Read supported benefits information from the account.",
                [
                    new AgentSubAreaDescriptor(
                        PetrolCard,
                        "Petrol card",
                        "Allow Financial Chat to read petrol card.",
                        [
                            Read(Operations.PetrolCardRead, "Petrol card benefits", "Read petrol card benefits from the signed-in account.")
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
