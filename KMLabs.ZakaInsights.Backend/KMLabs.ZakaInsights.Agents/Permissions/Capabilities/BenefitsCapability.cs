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
            public const string UpdateTrackedPetrolCardLimit = "updateTrackedPetrolCardLimit";
        }

        /// <summary>Builds this capability, its sub-areas and supported operations.</summary>
        /// <returns>The capability descriptor.</returns>
        public static AgentCapabilityDescriptor Describe()
        {
            return new AgentCapabilityDescriptor(
                Key,
                "Benefits",
                "Read benefits and propose updates to the app’s tracked employer contribution.",
                [
                    new AgentSubAreaDescriptor(
                        PetrolCard,
                        "Petrol card",
                        "Read petrol cards and propose updates to tracked monthly company limits.",
                        [
                            Read(Operations.PetrolCardRead, "Petrol card benefits", "Read petrol card benefits from the signed-in account."),
                            new AgentOperationDescriptor(Operations.UpdateTrackedPetrolCardLimit, "Update tracked petrol-card limit", "Change the app’s tracked company contribution, not the actual card limit.", AgentPermissionKind.Write)
                        ])
                ]);
        }

        private static AgentOperationDescriptor Read(string key, string name, string description)
        {
            return new AgentOperationDescriptor(key, name, description, AgentPermissionKind.Read);
        }
    }
}
