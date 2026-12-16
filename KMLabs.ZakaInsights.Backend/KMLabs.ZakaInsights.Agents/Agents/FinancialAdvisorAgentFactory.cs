using KMLabs.ZakaInsights.Agents.Services;
using AgentRunContext = KMLabs.ZakaInsights.Agents.Services.AgentRunContext;
using KMLabs.ZakaInsights.Agents.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Builds the restricted specialist that converts supplied financial evidence into practical guidance.
/// </summary>
public sealed class FinancialAdvisorAgentFactory
{
    private static readonly string Instructions = AgentInstructions.Load("financial-advisor-instructions.md");

    private readonly IAgentChatClientFactory _chatClientFactory;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a financial-advisor specialist factory.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates the configured model client.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware.</param>
    public FinancialAdvisorAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
    {
        _chatClientFactory = chatClientFactory;
        _loggerFactory = loggerFactory;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds a stateless advisor with no direct access to financial services or stored customer data.
    /// </summary>
    /// <returns>A financial-guidance agent suitable for use as a coordinator tool.</returns>
    public ChatClientAgent Create()
    {
        return _chatClientFactory.Create().AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "FinancialAdvisorAgent",
                Description = "Provides practical financial guidance using only evidence supplied by the coordinator.",
                ChatOptions = new ChatOptions
                {
                    Instructions = $"{Instructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}"
                },
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _serviceProvider);
    }
}
