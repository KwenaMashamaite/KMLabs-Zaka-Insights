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

        public FinancialInsightsAgentFactory(
            IOptions<AgentOptions> options,
            IEnumerable<IAgentToolProvider> toolProviders,
            SessionChatHistoryProvider historyProvider,
            ILogger<FinancialInsightsAgentFactory> logger)
        {
            _options = options.Value;
            _toolProviders = toolProviders;
            _historyProvider = historyProvider;
            _logger = logger;
        }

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

            return BuildChatClient().AsAIAgent(new ChatClientAgentOptions
            {
                Name = "ZakaInsightsAgent",
                ChatOptions = new ChatOptions
                {
                    Instructions = SystemInstructions,
                    Tools = tools
                },
                ChatHistoryProvider = _historyProvider
            });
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
