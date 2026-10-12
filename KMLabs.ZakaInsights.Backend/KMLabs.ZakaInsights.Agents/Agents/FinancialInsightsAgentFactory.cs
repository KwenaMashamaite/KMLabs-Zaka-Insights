using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace KMLabs.ZakaInsights.Agents.Agents
{
    /// <summary>
    /// Builds a configured <see cref="ChatClientAgent"/> with all registered financial-data tools
    /// and chat history wired up. Registered <see cref="IAgentToolProvider"/> implementations are
    /// discovered automatically.
    /// </summary>
    public sealed class FinancialInsightsAgentFactory
    {
        private static readonly string SystemInstructions = LoadInstructions();

        private static string LoadInstructions()
        {
            var assembly = typeof(FinancialInsightsAgentFactory).Assembly;
            var resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("system-instructions.md", StringComparison.Ordinal));

            using var stream = assembly.GetManifestResourceStream(resourceName)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }


        private readonly AgentOptions _options;
        private readonly IEnumerable<IAgentToolProvider> _toolProviders;
        private readonly SessionChatHistoryProvider _historyProvider;
        private readonly ILogger<FinancialInsightsAgentFactory> _logger;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Creates a factory for the authenticated financial insights agent and its model pipeline.
        /// </summary>
        /// <param name="options">The configured model provider, model, and endpoint credentials.</param>
        /// <param name="toolProviders">The providers that expose read-only financial tools to the model.</param>
        /// <param name="historyProvider">The user-scoped conversation history provider.</param>
        /// <param name="logger">The logger used for agent construction diagnostics.</param>
        /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
        /// <param name="serviceProvider">The scoped service provider available to agent middleware and adapters.</param>
        public FinancialInsightsAgentFactory(
            IOptions<AgentOptions> options,
            IEnumerable<IAgentToolProvider> toolProviders,
            SessionChatHistoryProvider historyProvider,
            ILogger<FinancialInsightsAgentFactory> logger,
            ILoggerFactory loggerFactory,
            IServiceProvider serviceProvider)
        {
            _options = options.Value;
            _toolProviders = toolProviders;
            _historyProvider = historyProvider;
            _logger = logger;
            _loggerFactory = loggerFactory;
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Builds an agent that can query registered financial services and persist user-owned chat history.
        /// </summary>
        /// <returns>A configured chat client agent for the current dependency-injection scope.</returns>
        public ChatClientAgent Create()
        {
            var providerList = _toolProviders.ToList();
            var providerNames = providerList.Select(provider => provider.ProviderName).ToList();

            _logger.LogDebug(
                "Creating agent with provider={Provider}, model={Model}, data providers=[{DataProviders}]",
                _options.Provider,
                _options.Model,
                string.Join(", ", providerNames));

            var tools = providerList
                .SelectMany(provider => provider.GetTools())
                .Cast<AITool>()
                .ToList();

            _logger.LogDebug(
                "Registered {ToolCount} tools across {ProviderCount} data provider(s).",
                tools.Count,
                providerList.Count);

            return BuildChatClient().AsAIAgent(
                new ChatClientAgentOptions
                {
                    Name = "ZakaInsightsAgent",
                    Description = "Answers questions using the authenticated user's financial data.",
                    ChatOptions = new ChatOptions
                    {
                        Instructions = SystemInstructions,
                        Tools = tools
                    },
                    ChatHistoryProvider = _historyProvider,
                    RequirePerServiceCallChatHistoryPersistence = true,
                    AllowConcurrentInvocation = false
                },
                _loggerFactory,
                _serviceProvider);
        }

        private IChatClient BuildChatClient()
        {
            return _options.Provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase)
                ? BuildAzureOpenAIChatClient()
                : BuildOpenAIChatClient();
        }

        private IChatClient BuildOpenAIChatClient()
        {
            var o = _options.OpenAI;

            if (string.IsNullOrWhiteSpace(o.ApiKey))
            {
                throw new InvalidOperationException(
                    "Agent:OpenAI:ApiKey is not configured. " +
                    "Set it in appsettings.Development.json or via an environment variable.");
            }

            var clientOptions = new OpenAIClientOptions();

            if (!string.IsNullOrWhiteSpace(o.BaseUrl))
            {
                clientOptions.Endpoint = new Uri(o.BaseUrl);
                _logger.LogDebug("Using custom OpenAI base URL: {BaseUrl}", o.BaseUrl);
            }

            _logger.LogDebug("Building OpenAI chat client with model={Model}.", _options.Model);

            return new OpenAIClient(new ApiKeyCredential(o.ApiKey), clientOptions)
                .GetChatClient(_options.Model)
                .AsIChatClient();
        }

        private IChatClient BuildAzureOpenAIChatClient()
        {
            var o = _options.AzureOpenAI;

            if (string.IsNullOrWhiteSpace(o.Endpoint))
            {
                throw new InvalidOperationException(
                    "Agent:AzureOpenAI:Endpoint must be configured when Agent:Provider is 'AzureOpenAI'.");
            }

            if (string.IsNullOrWhiteSpace(o.ApiKey))
            {
                throw new InvalidOperationException(
                    "Agent:AzureOpenAI:ApiKey must be configured when Agent:Provider is 'AzureOpenAI'.");
            }

            _logger.LogDebug(
                "Building Azure OpenAI chat client with endpoint={Endpoint}, model={Model}.",
                o.Endpoint,
                _options.Model);

            return new OpenAIClient(
                    new ApiKeyCredential(o.ApiKey),
                    new OpenAIClientOptions { Endpoint = new Uri(o.Endpoint) })
                .GetChatClient(_options.Model)
                .AsIChatClient();
        }
    }
}
