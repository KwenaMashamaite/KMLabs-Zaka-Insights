using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Builds the read-only specialist that retrieves and calculates facts from authenticated financial data.
/// </summary>
public sealed class FinancialDataAgentFactory
{
    private static readonly string Instructions = AgentInstructions.Load("financial-data-instructions.md");

    private readonly IAgentChatClientFactory _chatClientFactory;
    private readonly IEnumerable<IAgentToolProvider> _toolProviders;
    private readonly FinancialChatActivity _activity;
    private readonly FinancialToolOutcomeAdapter _outcomes;
    private readonly ILogger<FinancialDataAgentFactory> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a financial-data specialist factory.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates the configured model client.</param>
    /// <param name="toolProviders">The providers exposing authenticated read-only financial operations.</param>
    /// <param name="activity">Publishes safe events for actual financial-tool calls.</param>
    /// <param name="outcomes">Classifies read results for the interactive specialist.</param>
    /// <param name="logger">The logger used for specialist construction diagnostics.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware and tools.</param>
    public FinancialDataAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        IEnumerable<IAgentToolProvider> toolProviders,
        FinancialChatActivity activity,
        FinancialToolOutcomeAdapter outcomes,
        ILogger<FinancialDataAgentFactory> logger,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
    {
        _chatClientFactory = chatClientFactory;
        _toolProviders = toolProviders;
        _activity = activity;
        _outcomes = outcomes;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds a stateless specialist with access only to registered financial-data tools.
    /// </summary>
    /// <returns>A financial-data agent suitable for use as a coordinator tool.</returns>
    public ChatClientAgent Create()
    {
        var providers = _toolProviders.ToList();
        var tools = providers
            .SelectMany(provider => provider.GetTools())
            .Select(tool => new OutcomeReportingFinancialFunction(tool, _outcomes))
            .Select(tool => (AITool)new ActivityReportingFinancialFunction(tool, _activity))
            .ToList();

        _logger.LogDebug(
            "Creating financial-data agent with {ToolCount} tools across {ProviderCount} provider(s).",
            tools.Count,
            providers.Count);

        return _chatClientFactory.Create().AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "FinancialDataAgent",
                Description = "Retrieves and calculates facts from the authenticated user's financial data without giving advice.",
                ChatOptions = new ChatOptions
                {
                    Instructions = Instructions,
                    Tools = tools
                },
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _serviceProvider);
    }
}
