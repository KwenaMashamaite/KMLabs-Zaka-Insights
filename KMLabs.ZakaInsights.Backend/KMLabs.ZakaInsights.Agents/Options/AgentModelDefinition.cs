namespace KMLabs.ZakaInsights.Agents.Options
{
    /// <summary>Describes one model available from a host-supported AI provider.</summary>
    public sealed class AgentModelDefinition
    {
        /// <summary>Gets or sets the stable model key used in persisted selections.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the provider model identifier.</summary>
        public string ModelId { get; set; } = string.Empty;

        /// <summary>Gets or sets the model name shown to administrators.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the model purpose shown to administrators.</summary>
        public string Description { get; set; } = string.Empty;

        /// <summary>Gets or sets the trusted model context window in tokens.</summary>
        public int ContextWindowTokens { get; set; }

        /// <summary>Gets or sets the reasoning effort levels supported by this model.</summary>
        public List<AgentReasoningEffortDefinition> ReasoningEfforts { get; set; } = [];
    }
}
