using KMLabs.ZakaInsights.Agents.Services;
using AgentRunContext = KMLabs.ZakaInsights.Agents.Services.AgentRunContext;
using KMLabs.ZakaInsights.Agents.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Builds the isolated specialist that researches current public financial and economic information.
/// </summary>
public sealed class ExternalResearchAgentFactory
{
    private static readonly string Instructions = AgentInstructions.Load("external-research-instructions.md");

    private readonly IAgentChatClientFactory _chatClientFactory;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates an external-research specialist factory.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates a client capable of hosted web search.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware.</param>
    public ExternalResearchAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
    {
        _chatClientFactory = chatClientFactory;
        _loggerFactory = loggerFactory;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds a stateless researcher with web-search access and no access to stored customer data.
    /// </summary>
    /// <returns>An external-research agent suitable for use as a coordinator tool.</returns>
    public ChatClientAgent Create()
    {
        return _chatClientFactory.CreateHostedToolsClient().AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "ExternalResearchAgent",
                Description = "Researches current public financial and economic evidence without accessing customer data or providing advice.",
                ChatOptions = new ChatOptions
                {
                    Instructions = $"{Instructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}",
                    Tools = [new HostedWebSearchTool()]
                },
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _serviceProvider);
    }
}
