namespace KMLabs.ZakaInsights.Agents.Options
{
    /// <summary>Describes one reasoning effort level supported by a model.</summary>
    public sealed class AgentReasoningEffortDefinition
    {
        /// <summary>Gets or sets the stable effort key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the effort name shown to administrators.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Gets or sets the effort description shown to administrators.</summary>
        public string Description { get; set; } = string.Empty;
    }
}
