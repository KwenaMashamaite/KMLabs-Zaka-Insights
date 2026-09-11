using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Skills;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;

namespace KMLabs.ZakaInsights.Agents.Agents
{
    /// <summary>Creates the dedicated budget analysis agent with report-scoped data skills and no chat history.</summary>
    public sealed class BudgetAnalysisAgentFactory
    {
        private static readonly string Instructions = LoadInstructions();
        private readonly AgentOptions _options;

        public BudgetAnalysisAgentFactory(IOptions<AgentOptions> options)
        {
            _options = options.Value;
        }

        public AIAgent Create(BudgetAnalysisInput input)
        {
            var reportDataSkill = new BudgetReportDataSkill(input);
            return BuildChatClient().AsAIAgent(new ChatClientAgentOptions
            {
                Name = "BudgetAnalysisAgent",
                ChatOptions = new ChatOptions
                {
                    Instructions = Instructions,
                    Tools = reportDataSkill.GetTools().Cast<AITool>().ToList()
                }
            });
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
                options.Endpoint = new Uri(_options.OpenAI.BaseUrl);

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
