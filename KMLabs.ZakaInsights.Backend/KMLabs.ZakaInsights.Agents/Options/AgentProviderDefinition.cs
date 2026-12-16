namespace KMLabs.ZakaInsights.Agents.Options
{
    /// <summary>Describes one host-supported AI provider.</summary>
    public sealed class AgentProviderDefinition
    {
        /// <summary>Gets or sets the stable provider key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider name shown to administrators.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider description shown to administrators.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the models available from this provider.</summary>
        public List<AgentModelDefinition> Models { get; set; } = [];
    }
}
