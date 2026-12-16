using KMLabs.ZakaInsights.DTOs.Agent;

namespace KMLabs.ZakaInsights.Agents.Options
{
    public sealed class AgentOptions
    {
        public const string SectionName = "Agent";

        /// <summary>The fallback provider for runs without an explicit provider selection.</summary>
        public const string DefaultProvider = "OpenAI";

        /// <summary>Gets or sets the legacy host model or Azure deployment override.</summary>
        public string? Model { get; set; }

        /// <summary>Gets or sets the legacy host provider override.</summary>
        public string? Provider { get; set; }

        /// <summary>Gets or sets the host-managed provider and model catalog.</summary>
        public AgentProviderCatalogOptions ProviderCatalog { get; set; } = new();

        public OpenAIProviderOptions OpenAI { get; set; } = new();

        public AzureOpenAIProviderOptions AzureOpenAI { get; set; } = new();

        /// <summary>Gets or sets the approved public Financial Chat assistant name.</summary>
        public string? AssistantName { get; set; }

        /// <summary>Resolves the configured display name, falling back to product branding.</summary>
        public FinancialChatIdentity GetAssistantIdentity()
        {
            var name = AssistantName?.Trim();
            return new FinancialChatIdentity(name is { Length: > 0 and <= 80 } && !name.Any(char.IsControl)
                ? name
                : FinancialChatIdentity.ProductName);
        }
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
