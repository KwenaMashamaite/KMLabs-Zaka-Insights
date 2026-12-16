using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Responses;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Settings;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <inheritdoc />
public sealed class AgentChatClientFactory : IAgentChatClientFactory
{
    private readonly AgentOptions _options;
    private readonly ILogger<AgentChatClientFactory> _logger;
    private readonly FinancialChatExecutionSelection? _selection;

    /// <summary>
    /// Creates a shared agent chat-client factory from the configured provider settings.
    /// </summary>
    /// <param name="options">The configured provider, model, endpoint, and credentials.</param>
    /// <param name="logger">The logger used for client-construction diagnostics.</param>
    /// <param name="selection">The request's validated interactive override, when initialized.</param>
    public AgentChatClientFactory(
        IOptions<AgentOptions> options,
        ILogger<AgentChatClientFactory> logger,
        FinancialChatExecutionSelection? selection = null)
    {
        _options = options.Value;
        _logger = logger;
        _selection = selection;
    }

    /// <inheritdoc />
    public IChatClient Create()
    {
        if (_selection?.Current is { } selected)
        {
            return CreateSelectedResponsesClient(selected);
        }

        return _options.Provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase)
            ? CreateAzureOpenAIClient()
            : CreateOpenAIClient();
    }

    /// <inheritdoc />
    public IChatClient CreateInteractive()
    {
        if (_selection?.Current is { } selected)
        {
            return CreateSelectedResponsesClient(selected);
        }

        return _options.Provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase)
            ? CreateAzureOpenAIClient(singleAttempt: true)
            : CreateOpenAIClient(singleAttempt: true);
    }

    /// <inheritdoc />
    public IChatClient CreateHostedToolsClient()
    {
        if (_selection?.Current is { } selected)
        {
            return CreateSelectedResponsesClient(selected);
        }

        return _options.Provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase)
            ? CreateAzureOpenAIResponsesClient()
            : CreateOpenAIResponsesClient();
    }

    /// <inheritdoc />
    public bool SupportsPublicWebSearch() =>
        (_selection?.Current?.Provider ?? _options.Provider).Equals("OpenAI", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(_options.OpenAI.ApiKey) &&
        !string.IsNullOrWhiteSpace(_selection?.Current?.Model ?? _options.Model) &&
        (string.IsNullOrWhiteSpace(_options.OpenAI.BaseUrl) ||
            Uri.TryCreate(_options.OpenAI.BaseUrl, UriKind.Absolute, out var endpoint) &&
            endpoint.Scheme == Uri.UriSchemeHttps && endpoint.Host.Equals("api.openai.com", StringComparison.OrdinalIgnoreCase) &&
            endpoint.IsDefaultPort && string.IsNullOrEmpty(endpoint.UserInfo));

    private IChatClient CreateSelectedResponsesClient(FinancialChatProviderChoice selected)
    {
        var azure = selected.Provider == "AzureOpenAI";
        var key = azure ? _options.AzureOpenAI.ApiKey : _options.OpenAI.ApiKey;
        var endpoint = azure ? _options.AzureOpenAI.Endpoint : _options.OpenAI.BaseUrl;
        var clientOptions = CreateClientOptions(singleAttempt: true);
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            clientOptions.Endpoint = new Uri(endpoint);
        }

#pragma warning disable OPENAI001 // The validated catalog selects Responses models.
        var client = new OpenAIClient(new ApiKeyCredential(key), clientOptions)
            .GetResponsesClient().AsIChatClient(selected.Model!);
        return client.AsBuilder().ConfigureOptions(options =>
        {
            var effort = selected.Reasoning switch
            {
                "low" => ResponseReasoningEffortLevel.Low,
                "medium" => ResponseReasoningEffortLevel.Medium,
                "high" => ResponseReasoningEffortLevel.High,
                _ => (ResponseReasoningEffortLevel?)null
            };
            var previous = options.RawRepresentationFactory;
            options.RawRepresentationFactory = rawClient =>
            {
                var raw = previous?.Invoke(rawClient) as CreateResponseOptions ?? new CreateResponseOptions();
                raw.StoredOutputEnabled = false;
                if (effort is { } level)
                {
                    raw.ReasoningOptions = new ResponseReasoningOptions { ReasoningEffortLevel = level };
                }

                return raw;
            };
        }).Build();
#pragma warning restore OPENAI001
    }

    private IChatClient CreateOpenAIClient(bool singleAttempt = false)
    {
        var options = _options.OpenAI;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Agent:OpenAI:ApiKey is not configured. " +
                "Set it in appsettings.Development.json or via an environment variable.");
        }

        var clientOptions = CreateClientOptions(singleAttempt);
        if (!string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            clientOptions.Endpoint = new Uri(options.BaseUrl);
            _logger.LogDebug("Using custom OpenAI base URL: {BaseUrl}", options.BaseUrl);
        }

        _logger.LogDebug("Building OpenAI chat client with model={Model}.", _options.Model);
        return new OpenAIClient(new ApiKeyCredential(options.ApiKey), clientOptions)
            .GetChatClient(_options.Model)
            .AsIChatClient();
    }

    private IChatClient CreateAzureOpenAIClient(bool singleAttempt = false)
    {
        var options = _options.AzureOpenAI;
        if (string.IsNullOrWhiteSpace(options.Endpoint))
        {
            throw new InvalidOperationException(
                "Agent:AzureOpenAI:Endpoint must be configured when Agent:Provider is 'AzureOpenAI'.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Agent:AzureOpenAI:ApiKey must be configured when Agent:Provider is 'AzureOpenAI'.");
        }

        _logger.LogDebug(
            "Building Azure OpenAI chat client with endpoint={Endpoint}, model={Model}.",
            options.Endpoint,
            _options.Model);

        var clientOptions = CreateClientOptions(singleAttempt);
        clientOptions.Endpoint = new Uri(options.Endpoint);
        return new OpenAIClient(
                new ApiKeyCredential(options.ApiKey),
                clientOptions)
            .GetChatClient(_options.Model)
            .AsIChatClient();
    }

    private static OpenAIClientOptions CreateClientOptions(bool singleAttempt)
    {
        var options = new OpenAIClientOptions();
        if (singleAttempt)
        {
            options.RetryPolicy = new ClientRetryPolicy(0);
        }

        return options;
    }

    private IChatClient CreateOpenAIResponsesClient()
    {
        var options = _options.OpenAI;
        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Agent:OpenAI:ApiKey is not configured. " +
                "Set it in appsettings.Development.json or via an environment variable.");
        }

        var clientOptions = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(options.BaseUrl))
        {
            clientOptions.Endpoint = new Uri(options.BaseUrl);
        }

        _logger.LogDebug("Building OpenAI Responses client with model={Model}.", _options.Model);
#pragma warning disable OPENAI001 // Responses API support is required for provider-hosted web search.
        return new OpenAIClient(new ApiKeyCredential(options.ApiKey), clientOptions)
            .GetResponsesClient()
            .AsIChatClient(_options.Model);
#pragma warning restore OPENAI001
    }

    private IChatClient CreateAzureOpenAIResponsesClient()
    {
        var options = _options.AzureOpenAI;
        if (string.IsNullOrWhiteSpace(options.Endpoint))
        {
            throw new InvalidOperationException(
                "Agent:AzureOpenAI:Endpoint must be configured when Agent:Provider is 'AzureOpenAI'.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            throw new InvalidOperationException(
                "Agent:AzureOpenAI:ApiKey must be configured when Agent:Provider is 'AzureOpenAI'.");
        }

        _logger.LogDebug(
            "Building Azure OpenAI Responses client with endpoint={Endpoint}, model={Model}.",
            options.Endpoint,
            _options.Model);

#pragma warning disable OPENAI001 // Responses API support is required for provider-hosted web search.
        return new OpenAIClient(
                new ApiKeyCredential(options.ApiKey),
                new OpenAIClientOptions { Endpoint = new Uri(options.Endpoint) })
            .GetResponsesClient()
            .AsIChatClient(_options.Model);
#pragma warning restore OPENAI001
    }
}
