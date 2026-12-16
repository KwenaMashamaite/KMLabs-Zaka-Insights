using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Implements Azure OpenAI using an explicitly host-configured deployment.</summary>
public sealed class AzureOpenAiAgentProvider(IOptions<AzureOpenAIProviderOptions> configured) : OpenAiCompatibleAgentProvider
{
    /// <summary>The stable Azure OpenAI configuration key.</summary>
    public const string ProviderKey = "AzureOpenAI";
    private readonly AzureOpenAIProviderOptions _options = configured.Value;

    /// <inheritdoc />
    public override string Key => ProviderKey;

    /// <inheritdoc />
    public override bool IsInteractiveModelAvailable(string model) =>
        !string.IsNullOrWhiteSpace(_options.ApiKey) &&
        Uri.TryCreate(_options.Endpoint, UriKind.Absolute, out var endpoint) &&
        endpoint.Scheme == Uri.UriSchemeHttps &&
        model is { Length: > 0 and <= 120 } &&
        model.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.');

    /// <inheritdoc />
    public override string? GetLegacyInteractiveDeployment() => _options.InteractiveHostedDeployment;

    /// <inheritdoc />
    public override bool SupportsPublicWebSearch(string model) => false;

    /// <inheritdoc />
    protected override OpenAIClient CreateSdkClient(bool singleAttempt)
    {
        if (string.IsNullOrWhiteSpace(_options.Endpoint) || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Agent:AzureOpenAI requires a configured endpoint and API key.");
        }

        return new OpenAIClient(new ApiKeyCredential(_options.ApiKey), CreateSdkOptions(_options.Endpoint, singleAttempt));
    }
}
