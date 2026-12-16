using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Skills;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace KMLabs.ZakaInsights.Agents.Agents
{
    /// <summary>
    /// Creates the dedicated budget analysis agent with report-scoped data tools and no conversation history.
    /// </summary>
    public sealed class BudgetAnalysisAgentFactory
    {
        private static readonly string Instructions = LoadInstructions();
        private readonly AgentOptions _options;
        private readonly ILoggerFactory _loggerFactory;
        private readonly IServiceProvider _serviceProvider;

        /// <summary>
        /// Creates a factory for isolated budget-report analysis agents.
        /// </summary>
        /// <param name="options">The configured model provider, model, and endpoint credentials.</param>
        /// <param name="loggerFactory">The logger factory supplied to the Agent Framework pipeline.</param>
        /// <param name="serviceProvider">The scoped service provider available to agent middleware and adapters.</param>
        public BudgetAnalysisAgentFactory(
            IOptions<AgentOptions> options,
            ILoggerFactory loggerFactory,
            IServiceProvider serviceProvider)
        {
            _options = options.Value;
            _loggerFactory = loggerFactory;
            _serviceProvider = serviceProvider;
        }

        /// <summary>
        /// Builds a stateless agent whose tools expose only the supplied, pre-calculated report model.
        /// </summary>
        /// <param name="input">The financial report model available to the analysis tools.</param>
        /// <returns>A configured agent for one budget-report analysis operation.</returns>
        public AIAgent Create(BudgetAnalysisInput input)
        {
            var reportDataSkill = new BudgetReportDataSkill(input);
            return BuildChatClient().AsAIAgent(
                new ChatClientAgentOptions
                {
                    Name = "BudgetAnalysisAgent",
                    Description = "Produces structured analysis from a prepared budget report model.",
                    ChatOptions = new ChatOptions
                    {
                        Instructions = $"{Instructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}",
                        Tools = reportDataSkill.GetTools().Cast<AITool>().ToList()
                    },
                    AllowConcurrentInvocation = false
                },
                _loggerFactory,
                _serviceProvider);
        }

        private IChatClient BuildChatClient()
        {
            if (_options.Provider.Equals("AzureOpenAI", StringComparison.OrdinalIgnoreCase))
            {
                return new OpenAIClient(
                        new ApiKeyCredential(_options.AzureOpenAI.ApiKey),
                        new OpenAIClientOptions { Endpoint = new Uri(_options.AzureOpenAI.Endpoint) })
                    .GetChatClient(_options.Model)
                    .AsIChatClient();
            }

            var options = new OpenAIClientOptions();

            if (!string.IsNullOrWhiteSpace(_options.OpenAI.BaseUrl))
            {
                options.Endpoint = new Uri(_options.OpenAI.BaseUrl);
            }

            return new OpenAIClient(new ApiKeyCredential(_options.OpenAI.ApiKey), options)
                .GetChatClient(_options.Model)
                .AsIChatClient();
        }

        private static string LoadInstructions()
        {
            var assembly = typeof(BudgetAnalysisAgentFactory).Assembly;
            var name = assembly.GetManifestResourceNames()
                .Single(item => item.EndsWith("budget-analysis-instructions.md", StringComparison.Ordinal));
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
