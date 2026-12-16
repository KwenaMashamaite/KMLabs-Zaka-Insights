namespace KMLabs.ZakaInsights.Agents.Options
{
    /// <summary>Defines the AI providers, models, and reasoning options available to the host.</summary>
    public sealed class AgentProviderCatalogOptions
    {
        /// <summary>Gets or sets the provider selected when no administrator override exists.</summary>
        public string DefaultProviderKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the model selected when no administrator override exists.</summary>
        public string DefaultModelKey { get; set; } = string.Empty;

        /// <summary>Gets or sets the reasoning effort selected when no administrator override exists.</summary>
        public string? DefaultReasoningEffortKey { get; set; }

        /// <summary>Gets or sets the provider definitions supported by the host.</summary>
        public List<AgentProviderDefinition> Providers { get; set; } = [];
    }
}
