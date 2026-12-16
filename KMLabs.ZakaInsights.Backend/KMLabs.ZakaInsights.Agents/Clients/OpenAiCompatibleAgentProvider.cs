using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Responses;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Shares SDK mechanics between providers that explicitly opt into the OpenAI protocol.</summary>
public abstract class OpenAiCompatibleAgentProvider : IAgentProviderClientFactory
{
    /// <inheritdoc />
    public abstract string Key { get; }

    /// <inheritdoc />
    public abstract bool IsInteractiveModelAvailable(string model);

    /// <inheritdoc />
    public virtual string? GetLegacyInteractiveDeployment() => null;

    /// <inheritdoc />
    public abstract bool SupportsPublicWebSearch(string model);

    /// <summary>Builds the provider SDK client using this adapter's host-managed credentials.</summary>
    protected abstract OpenAIClient CreateSdkClient(bool singleAttempt);

    /// <summary>Creates the appropriate SDK transport options without logging the endpoint or key.</summary>
    protected static OpenAIClientOptions CreateSdkOptions(string? endpoint, bool singleAttempt)
    {
        var options = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var address))
            {
                throw new InvalidOperationException("The configured AI provider endpoint is invalid.");
            }

            options.Endpoint = address;
        }

        if (singleAttempt) options.RetryPolicy = new ClientRetryPolicy(0);
        return options;
    }

    /// <inheritdoc />
    public IChatClient Create(AgentProviderClientRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Model))
        {
            throw new InvalidOperationException("The assistant model is not configured.");
        }

        var sdk = CreateSdkClient(request.SingleAttempt);
        if (!request.UseHostedTools && !request.IsInteractiveOverride && request.Reasoning is null)
        {
            return sdk.GetChatClient(request.Model).AsIChatClient();
        }

#pragma warning disable OPENAI001 // The OpenAI-compatible providers use Responses for hosted tools.
        var client = sdk.GetResponsesClient().AsIChatClient(request.Model);
        if (!request.IsInteractiveOverride) return client;

        return client.AsBuilder().ConfigureOptions(options =>
        {
            var effort = request.Reasoning switch
            {
                "none" => ResponseReasoningEffortLevel.None,
                "low" => ResponseReasoningEffortLevel.Low,
                "medium" => ResponseReasoningEffortLevel.Medium,
                "high" => ResponseReasoningEffortLevel.High,
                "xhigh" or "extra-high" => ResponseReasoningEffortLevel.ExtraHigh,
                "max" => new ResponseReasoningEffortLevel("max"),
                null => (ResponseReasoningEffortLevel?)null,
                _ => throw new InvalidOperationException("The configured reasoning effort is unsupported by this adapter.")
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
}
