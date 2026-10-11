using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using KMLabs.ZakaInsights.Application.Interfaces;

namespace KMLabs.ZakaInsights.Agents.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddAgents(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            // Options
            services.Configure<AgentOptions>(
                configuration.GetSection(AgentOptions.SectionName));

            // Services
            services.AddSingleton<UserChatSessionStore>();
            services.AddSingleton<SessionChatHistoryProvider>();
            services.AddScoped<IAgentToolProvider, CapitecBankToolProvider>();
            services.AddScoped<IAgentToolProvider, DiscoveryBankToolProvider>();
            services.AddScoped<IAgentToolProvider, FinancialDataToolProvider>();
            services.AddScoped<IAgentToolProvider, CategorizationToolProvider>();
            services.AddScoped<IAgentToolProvider, BudgetToolProvider>();
            services.AddScoped<IAgentToolProvider, SavingsToolProvider>();
            services.AddScoped<IAgentToolProvider, SalaryToolProvider>();
            services.AddScoped<IAgentToolProvider, LoanToolProvider>();
            services.AddScoped<IAgentToolProvider, BenefitsToolProvider>();
            services.AddScoped<IAgentToolProvider, ReportsToolProvider>();
            services.AddScoped<IFinancialInsightsAgent, AgentRunnerService>();

            // Factory is scoped so it receives the scoped providers and history.
            services.AddScoped<FinancialInsightsAgentFactory>();
            services.AddScoped<BudgetAnalysisAgentFactory>();
            services.AddScoped<IBudgetAnalysisAgent, BudgetAnalysisAgentService>();

            return services;
        }
    }
}
