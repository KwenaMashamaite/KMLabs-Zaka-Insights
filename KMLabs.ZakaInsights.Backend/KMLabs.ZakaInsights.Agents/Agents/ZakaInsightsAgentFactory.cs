using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Builds the customer-facing coordinator that owns conversation context, delegates specialist work,
/// enforces capability settings, and produces the final response.
/// </summary>
public sealed class ZakaInsightsAgentFactory
{
    private static readonly string Instructions = AgentInstructions.Load(
        "zaka-insights-agent-instructions.md");
    private static readonly string FinancialGuidanceEnabledInstructions = AgentInstructions.Load(
        "financial-guidance-enabled-instructions.md");
    private static readonly string FinancialGuidanceDisabledInstructions = AgentInstructions.Load(
        "financial-guidance-disabled-instructions.md");
    private static readonly string ExternalResearchEnabledInstructions = AgentInstructions.Load(
        "external-research-enabled-instructions.md");
    private static readonly string ExternalResearchDisabledInstructions = AgentInstructions.Load(
        "external-research-disabled-instructions.md");

    private readonly IAgentChatClientFactory _chatClientFactory;
    private readonly FinancialDataAgentFactory _financialDataAgentFactory;
    private readonly FinancialAdvisorAgentFactory _financialAdvisorAgentFactory;
    private readonly ExternalResearchAgentFactory _externalResearchAgentFactory;
    private readonly IUserSettingsService _userSettingsService;
    private readonly SessionChatHistoryProvider _historyProvider;
    private readonly ILogger<ZakaInsightsAgentFactory> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates the customer-facing coordinator factory and its specialist dependencies.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates the configured model client.</param>
    /// <param name="financialDataAgentFactory">The factory for the read-only data specialist.</param>
    /// <param name="financialAdvisorAgentFactory">The factory for the restricted guidance specialist.</param>
    /// <param name="externalResearchAgentFactory">The factory for the public-information research specialist.</param>
    /// <param name="userSettingsService">The service used to enforce the user's optional AI capabilities.</param>
    /// <param name="historyProvider">The provider that restores and persists customer conversation history.</param>
    /// <param name="logger">The logger used for coordinator construction diagnostics.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware.</param>
    public ZakaInsightsAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        FinancialDataAgentFactory financialDataAgentFactory,
        FinancialAdvisorAgentFactory financialAdvisorAgentFactory,
        ExternalResearchAgentFactory externalResearchAgentFactory,
        IUserSettingsService userSettingsService,
        SessionChatHistoryProvider historyProvider,
        ILogger<ZakaInsightsAgentFactory> logger,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider)
    {
        _chatClientFactory = chatClientFactory;
        _financialDataAgentFactory = financialDataAgentFactory;
        _financialAdvisorAgentFactory = financialAdvisorAgentFactory;
        _externalResearchAgentFactory = externalResearchAgentFactory;
        _userSettingsService = userSettingsService;
        _historyProvider = historyProvider;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _serviceProvider = serviceProvider;
    }

    /// <summary>
    /// Builds the coordinator with the data specialist and each optional specialist enabled by the user.
    /// </summary>
    /// <param name="ct">Stops the user-preference lookup when cancellation is requested.</param>
    /// <returns>A configured customer-facing agent for the current authenticated scope.</returns>
    public async Task<ChatClientAgent> CreateAsync(CancellationToken ct = default)
    {
        var financialAdvisorEnabled = await _userSettingsService.IsFinancialAdvisorEnabledAsync(ct);
        var externalResearchEnabled = await _userSettingsService.IsExternalResearchEnabledAsync(ct);
        var dataAgent = _financialDataAgentFactory.Create();
        var tools = new List<AITool>
        {
            dataAgent.AsAIFunction(new AIFunctionFactoryOptions
            {
                Name = "RetrieveFinancialFacts",
                Description = "Retrieve or verify facts, calculations, transactions, budgets, accounts, savings, salary, debt, benefits, reports, or rules from the authenticated user's financial data."
            })
        };

        if (financialAdvisorEnabled)
        {
            var advisorAgent = _financialAdvisorAgentFactory.Create();
            tools.Add(advisorAgent.AsAIFunction(new AIFunctionFactoryOptions
            {
                Name = "ProvideFinancialGuidance",
                Description = "Provide practical guidance about spending, budgets, cash flow, savings, or debt using verified financial evidence included in the query."
            }));
        }

        if (externalResearchEnabled)
        {
            var researchAgent = _externalResearchAgentFactory.Create();
            tools.Add(researchAgent.AsAIFunction(new AIFunctionFactoryOptions
            {
                Name = "ResearchExternalEvidence",
                Description = "Research current public financial, employment, economic, industry, regulatory, or market evidence and return source-backed facts."
            }));
        }

        _logger.LogDebug(
            "Creating ZakaInsights coordinator. FinancialAdvisorEnabled={FinancialAdvisorEnabled} ExternalResearchEnabled={ExternalResearchEnabled} ToolCount={ToolCount}.",
            financialAdvisorEnabled,
            externalResearchEnabled,
            tools.Count);

        var financialGuidanceInstructions = financialAdvisorEnabled
            ? FinancialGuidanceEnabledInstructions
            : FinancialGuidanceDisabledInstructions;
        var externalResearchInstructions = externalResearchEnabled
            ? ExternalResearchEnabledInstructions
            : ExternalResearchDisabledInstructions;
        var effectiveInstructions = $"{Instructions}\n\n{financialGuidanceInstructions}\n\n{externalResearchInstructions}";

        return _chatClientFactory.Create().AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = "ZakaInsightsAgent",
                Description = "Routes financial-data and guidance requests to restricted specialists and returns the final customer response.",
                ChatOptions = new ChatOptions
                {
                    Instructions = effectiveInstructions,
                    Tools = tools
                },
                ChatHistoryProvider = _historyProvider,
                RequirePerServiceCallChatHistoryPersistence = true,
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _serviceProvider);
    }
}
