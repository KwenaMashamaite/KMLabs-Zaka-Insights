using KMLabs.ZakaInsights.DTOs.Agent;
using KMLabs.ZakaInsights.Agents.Services;
using AgentRunContext = KMLabs.ZakaInsights.Agents.Services.AgentRunContext;
using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Tools;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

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
    private readonly ExternalResearchTool _externalResearchTool;
    private readonly CurrentDateTimeTool _currentDateTimeTool;
    private readonly ExternalResearchOptions _externalResearchOptions;
    private readonly IUserSettingsService _userSettingsService;
    private readonly SessionChatHistoryProvider _historyProvider;
    private readonly ILogger<ZakaInsightsAgentFactory> _logger;
    private readonly ILoggerFactory _loggerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly IServiceProvider _serviceProvider;
    private readonly IAgentPermissionService _permissions;
    private readonly IInteractiveAgentUserContext _currentUser;
    private readonly FinancialChatIdentity _assistantIdentity;

    /// <summary>
    /// Creates the customer-facing coordinator factory and its specialist dependencies.
    /// </summary>
    /// <param name="chatClientFactory">The factory that creates the configured model client.</param>
    /// <param name="financialDataAgentFactory">The factory for the restricted financial data specialist.</param>
    /// <param name="financialAdvisorAgentFactory">The factory for the restricted guidance specialist.</param>
    /// <param name="externalResearchTool">The constrained public-information research tool.</param>
    /// <param name="currentDateTimeTool">The always-available, read-only system clock tool.</param>
    /// <param name="externalResearchOptions">The market and currency enforced for external research.</param>
    /// <param name="userSettingsService">The service used to enforce the user's optional AI capabilities.</param>
    /// <param name="historyProvider">The provider that restores and persists customer conversation history.</param>
    /// <param name="logger">The logger used for coordinator construction diagnostics.</param>
    /// <param name="timeProvider">Provides the interactive recovery backoff timer.</param>
    /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
    /// <param name="serviceProvider">The scoped services available to agent middleware.</param>
    /// <param name="currentUser">The authenticated interactive request.</param>
    /// <param name="permissions">Resolves current authenticated tool permissions before model composition.</param>
    /// <param name="agentOptions">The host-managed assistant identity.</param>
    public ZakaInsightsAgentFactory(
        IAgentChatClientFactory chatClientFactory,
        FinancialDataAgentFactory financialDataAgentFactory,
        FinancialAdvisorAgentFactory financialAdvisorAgentFactory,
        ExternalResearchTool externalResearchTool,
        CurrentDateTimeTool currentDateTimeTool,
        IOptions<ExternalResearchOptions> externalResearchOptions,
        IUserSettingsService userSettingsService,
        SessionChatHistoryProvider historyProvider,
        ILogger<ZakaInsightsAgentFactory> logger,
        TimeProvider timeProvider,
        ILoggerFactory loggerFactory,
        IServiceProvider serviceProvider,
        IAgentPermissionService permissions,
        IInteractiveAgentUserContext currentUser,
        IOptions<AgentOptions> agentOptions)
    {
        _chatClientFactory = chatClientFactory;
        _financialDataAgentFactory = financialDataAgentFactory;
        _financialAdvisorAgentFactory = financialAdvisorAgentFactory;
        _externalResearchTool = externalResearchTool;
        _currentDateTimeTool = currentDateTimeTool;
        _externalResearchOptions = externalResearchOptions.Value;
        _userSettingsService = userSettingsService;
        _historyProvider = historyProvider;
        _logger = logger;
        _loggerFactory = loggerFactory;
        _timeProvider = timeProvider;
        _serviceProvider = serviceProvider;
        _permissions = permissions;
        _currentUser = currentUser;
        _assistantIdentity = agentOptions.Value.GetAssistantIdentity();
    }

    /// <summary>
    /// Builds the coordinator with the data specialist and each optional specialist enabled by the user.
    /// </summary>
    /// <param name="activeUserMessage">The actual first message of the interactive user turn.</param>
    /// <param name="ct">Stops the user-preference lookup when cancellation is requested.</param>
    /// <returns>A configured customer-facing agent for the current authenticated scope.</returns>
    public async Task<ChatClientAgent> CreateAsync(ChatMessage activeUserMessage, CancellationToken ct = default)
    {
        var financialAdvisorEnabled = await _userSettingsService.IsFinancialAdvisorEnabledAsync(ct);
        var externalResearchEnabled = await _userSettingsService.IsExternalResearchEnabledAsync(ct);
        var owner = _currentUser.AuthenticatedUserId;
        if (string.IsNullOrWhiteSpace(owner))
        {
            throw new UnauthorizedAccessException("Financial Chat requires an authenticated account.");
        }

        var grants = await _permissions.GetPermissionSetAsync(owner, ct);
        var dataAgent = _financialDataAgentFactory.Create(grants, owner, out var canDelegate);
        var tools = new List<AITool> { _currentDateTimeTool.Create() };
        if (dataAgent is not null)
        {
            var delegation = dataAgent.AsAIFunction(new AIFunctionFactoryOptions
            {
                Name = "RetrieveFinancialFacts",
                Description = "Retrieve or verify permitted facts, or propose an explicitly requested supported change to the authenticated user's financial data."
            });
            tools.Add(new AuthorizedAgentFunction(delegation, canDelegate));
        }

        if (financialAdvisorEnabled)
        {
            var advisorAgent = _financialAdvisorAgentFactory.Create();
            var guidance = advisorAgent.AsAIFunction(new AIFunctionFactoryOptions
            {
                Name = "ProvideFinancialGuidance",
                Description = "Provide practical guidance about spending, budgets, cash flow, savings, or debt using verified financial evidence included in the query."
            });
            tools.Add(new AuthorizedAgentFunction(guidance, _userSettingsService.IsFinancialAdvisorEnabledAsync));
        }

        if (externalResearchEnabled)
        {
            tools.Add(new AuthorizedAgentFunction(_externalResearchTool.Create(), _userSettingsService.IsExternalResearchEnabledAsync));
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
        if (externalResearchEnabled)
        {
            externalResearchInstructions = $"{externalResearchInstructions}\n" +
                $"- The configured customer market is {_externalResearchOptions.Market}, and its currency is {_externalResearchOptions.CurrencyCode}.";
        }

        var effectiveInstructions = $"Your public assistant name is {_assistantIdentity.DisplayName}. " +
            $"When asked your name or who you are, identify yourself by that name.\n\n{Instructions}\n\n{financialGuidanceInstructions}\n\n{externalResearchInstructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}";

        var chatClient = new RecoveringFinancialChatClient(
            _chatClientFactory.CreateInteractive(), activeUserMessage, _timeProvider, _logger);
        return chatClient.AsAIAgent(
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
