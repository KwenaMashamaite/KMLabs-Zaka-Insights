using KMLabs.ZakaInsights.Agents.Services;
using AgentRunContext = KMLabs.ZakaInsights.Agents.Services.AgentRunContext;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Builds the restricted specialist for financial reads and user-requested supported changes.
/// </summary>
public sealed class FinancialDataAgentFactory
{
    private static readonly string Instructions = AgentInstructions.Load("financial-data-instructions.md");

    private readonly IAgentChatClientFactory _chatClientFactory;
    private readonly AgentToolComposer _toolComposer;
    private readonly ILogger<FinancialDataAgentFactory> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a financial-data specialist factory.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates the configured model client.</param>
    /// <param name="toolComposer">Selects and secures the granted model-facing tools.</param>
    /// <param name="logger">The logger used for specialist construction diagnostics.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware and tools.</param>
    public FinancialDataAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        AgentToolComposer toolComposer,
        ILogger<FinancialDataAgentFactory> logger,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
    {
        _chatClientFactory = chatClientFactory;
        _toolComposer = toolComposer;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds a stateless specialist with access only to registered financial-data tools.
    /// </summary>
    /// <param name="grants">The current effective and owner-bound grants.</param>
    /// <param name="owner">The interactive account bound to the grant set.</param>
    /// <param name="canDelegate">Fresh authorization for entering the data specialist.</param>
    /// <returns>A restricted data specialist or null when the model must not receive this delegation.</returns>
    public ChatClientAgent? Create(AgentPermissionSet grants, string owner, out Func<CancellationToken, Task<bool>> canDelegate)
    {
        var tools = _toolComposer.Compose(grants, owner, out canDelegate);
        if (tools.Count == 0)
        {
            return null;
        }

        _logger.LogDebug("Creating financial-data agent with {ToolCount} granted tools.", tools.Count);

        return _chatClientFactory.Create().AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "FinancialDataAgent",
                Description = "Retrieves account-scoped facts or proposes explicitly requested supported changes without giving advice.",
                ChatOptions = new ChatOptions
                {
                    Instructions = $"{Instructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}",
                    Tools = tools.ToList()
                },
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _serviceProvider);
    }
}
