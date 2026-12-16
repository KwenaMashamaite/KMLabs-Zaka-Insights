using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Agents.Services;

/// <summary>Lists validated selectable interactive providers without returning host credentials or endpoint URLs.</summary>
public sealed class FinancialChatProviderCatalog(IOptions<AgentOptions> options)
{
    private readonly AgentOptions _host = options.Value;

    /// <summary>Gets the existing server-configured fallback.</summary>
    public FinancialChatProviderChoice Host => new(_host.Provider, _host.Model, null);

    /// <summary>Gets only model choices that have a configured compatible provider.</summary>
    public IReadOnlyList<FinancialChatProviderModel> GetModels()
    {
        var options = new List<FinancialChatProviderModel>();
        if (!string.IsNullOrWhiteSpace(_host.OpenAI.ApiKey) && IsOfficialOpenAiEndpoint(_host.OpenAI.BaseUrl))
        {
            options.Add(new("OpenAI", "gpt-6.2-sol", "GPT-6.2 Sol", ["low", "medium", "high"]));
            options.Add(new("OpenAI", "gpt-6.3-astra", "GPT-6.3 Astra", ["low", "medium", "high"]));
        }

        if (!string.IsNullOrWhiteSpace(_host.AzureOpenAI.ApiKey) &&
            Uri.TryCreate(_host.AzureOpenAI.Endpoint, UriKind.Absolute, out var endpoint) &&
            endpoint.Scheme == Uri.UriSchemeHttps &&
            _host.AzureOpenAI.InteractiveHostedDeployment is { Length: > 0 and <= 120 } deployment &&
            deployment.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.'))
        {
            options.Add(new("AzureOpenAI", deployment, "Configured Azure Responses deployment", []));
        }

        return options;
    }

    /// <summary>Checks whether the requested selection is still valid under current host configuration.</summary>
    public bool IsSupported(FinancialChatProviderChoice choice) =>
        GetModels().Any(model => string.Equals(model.Provider, choice.Provider, StringComparison.Ordinal) &&
            string.Equals(model.Model, choice.Model, StringComparison.Ordinal) &&
            (choice.Reasoning is null || model.ReasoningOptions.Contains(choice.Reasoning, StringComparer.Ordinal)));

    private static bool IsOfficialOpenAiEndpoint(string? endpoint) =>
        string.IsNullOrWhiteSpace(endpoint) || Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase) &&
        uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo);
}
