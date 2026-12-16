using Microsoft.Extensions.AI;

namespace KMLabs.ZakaInsights.Agents.Interfaces;

/// <summary>
/// Creates configured chat clients for local ZakaInsights agents.
/// </summary>
public interface IAgentChatClientFactory
{
    /// <summary>
    /// Creates a chat client using the configured model provider, model, endpoint, and credentials.
    /// </summary>
    /// <returns>A configured chat client for one agent instance.</returns>
    IChatClient Create();

    /// <summary>
    /// Creates an interactive coordinator client without SDK-level retries. The turn owns recovery.
    /// </summary>
    /// <returns>A provider client with one attempt per inference call.</returns>
    IChatClient CreateInteractive();

    /// <summary>
    /// Creates a Responses API chat client capable of invoking provider-hosted tools such as web search.
    /// </summary>
    /// <returns>A configured chat client for an agent that requires hosted tools.</returns>
    IChatClient CreateHostedToolsClient();

    /// <summary>Gets whether the configured provider endpoint can safely run isolated public web search.</summary>
    bool SupportsPublicWebSearch();
}
