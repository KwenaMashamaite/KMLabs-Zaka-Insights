namespace KMLabs.ZakaInsights.Agents.Options
{
    public sealed class AgentOptions
    {
        public const string SectionName = "Agent";

        /// <summary>
        /// The model identifier to use (e.g. "gpt-4o-mini", "gpt-4o").
        /// </summary>
        public string Model { get; set; } = "gpt-4o-mini";

        /// <summary>
        /// The AI provider to use. Supported values: "OpenAI", "AzureOpenAI".
        /// </summary>
        public string Provider { get; set; } = "OpenAI";

        public OpenAIProviderOptions OpenAI { get; set; } = new();

        public AzureOpenAIProviderOptions AzureOpenAI { get; set; } = new();
    }

    public sealed class OpenAIProviderOptions
    {
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Optional custom base URL (e.g. for a proxy or compatible endpoint).
        /// </summary>
        public string? BaseUrl { get; set; }
    }

    public sealed class AzureOpenAIProviderOptions
    {
        public string Endpoint { get; set; } = string.Empty;

        /// <summary>Optional alternate deployment confirmed by the host to support Responses and hosted tools.</summary>
        public string? InteractiveHostedDeployment { get; set; }
        public string ApiKey { get; set; } = string.Empty;
    }
}
