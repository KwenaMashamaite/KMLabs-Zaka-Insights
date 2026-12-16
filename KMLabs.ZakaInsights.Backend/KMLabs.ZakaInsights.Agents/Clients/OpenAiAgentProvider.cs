using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Implements the configured direct OpenAI chat and hosted-tool provider.</summary>
public sealed class OpenAiAgentProvider(IOptions<OpenAIProviderOptions> configured) : OpenAiCompatibleAgentProvider
{
    /// <summary>The stable OpenAI configuration key.</summary>
    public const string ProviderKey = "OpenAI";
    private readonly OpenAIProviderOptions _options = configured.Value;

    /// <inheritdoc />
    public override string Key => ProviderKey;

    /// <inheritdoc />
    public override bool IsInteractiveModelAvailable(string model) => IsDirectConfigured();

    /// <inheritdoc />
    public override bool SupportsPublicWebSearch(string model) => !string.IsNullOrWhiteSpace(model) && IsDirectConfigured();

    /// <inheritdoc />
    protected override OpenAIClient CreateSdkClient(bool singleAttempt)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Agent:OpenAI:ApiKey is not configured.");
        }

        return new OpenAIClient(new ApiKeyCredential(_options.ApiKey), CreateSdkOptions(_options.BaseUrl, singleAttempt));
    }

    private bool IsDirectConfigured() =>
        !string.IsNullOrWhiteSpace(_options.ApiKey) &&
        (string.IsNullOrWhiteSpace(_options.BaseUrl) ||
            Uri.TryCreate(_options.BaseUrl, UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttps && uri.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase) &&
            uri.IsDefaultPort && string.IsNullOrEmpty(uri.UserInfo));
}
