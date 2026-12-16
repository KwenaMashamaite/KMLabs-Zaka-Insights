using KMLabs.ZakaInsights.Agents.Definitions;
using KMLabs.ZakaInsights.Agents.Factories;
﻿using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Agents;
using KMLabs.ZakaInsights.Agents.Approvals;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Agents.Context;
using KMLabs.ZakaInsights.Agents.History;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Agents.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Agents.Jobs;

namespace KMLabs.ZakaInsights.Agents.Extensions
{
    /// <summary>
    /// Provides dependency registration for financial agents, tools, conversation history,
    /// and scheduled history retention.
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the financial agent subsystem and selects the configured chat history store.
        /// </summary>
        /// <param name="services">The service collection receiving agent registrations.</param>
        /// <param name="configuration">The application configuration containing agent and chat-history options.</param>
        /// <returns>The same service collection for additional application composition.</returns>
        /// <remarks>
        /// Database storage is registered when persistent history is enabled; otherwise a
        /// process-local in-memory store is registered behind the same abstraction.
        /// </remarks>
        public static IServiceCollection AddAgents(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var chatHistorySection = configuration.GetRequiredSection(
                ChatHistoryOptions.SectionName);
            var persistentChatHistoryEnabled = chatHistorySection
                .GetValue<bool?>(nameof(ChatHistoryOptions.PersistentStorageEnabled))
                ?? throw new InvalidOperationException(
                    "ChatHistory:PersistentStorageEnabled must be configured.");
            var cleanupInterval = chatHistorySection
                .GetValue<TimeSpan?>(nameof(ChatHistoryOptions.CleanupInterval))
                ?? throw new InvalidOperationException(
                    "ChatHistory:CleanupInterval must be configured.");
            if (cleanupInterval <= TimeSpan.Zero)
            {
                throw new InvalidOperationException(
                    "ChatHistory:CleanupInterval must be greater than zero.");
            }

            // Options
            services.Configure<AgentOptions>(
                configuration.GetSection(AgentOptions.SectionName));
            services
                .AddOptions<ExternalResearchOptions>()
                .Bind(configuration.GetRequiredSection(ExternalResearchOptions.SectionName))
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.Market),
                    "ExternalResearch:Market must be configured.")
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.CurrencyCode),
                    "ExternalResearch:CurrencyCode must be configured.")
                .ValidateOnStart();
            services
                .AddOptions<ChatHistoryOptions>()
                .Bind(chatHistorySection)
                .Validate(options => options.CleanupInterval > TimeSpan.Zero,
                    "ChatHistory:CleanupInterval must be greater than zero.")
                .ValidateOnStart();

            services.TryAddSingleton<TimeProvider>(TimeProvider.System);
            services.AddSingleton<CurrentDateTimeTool>();

            // Services
            if (persistentChatHistoryEnabled)
            {
                services.AddScoped<IChatHistoryStore, DatabaseChatHistoryStore>();
            }
            else
            {
                services.AddSingleton<IChatHistoryStore, InMemoryChatHistoryStore>();
            }

            services.AddScoped<IChatHistoryService, ChatHistoryService>();
            services.Configure<ChatContextOptions>(configuration.GetSection(ChatContextOptions.SectionName));
            services.Configure<ChatDictationOptions>(configuration.GetSection(ChatDictationOptions.SectionName));
            services.AddScoped<IChatDictationProvider, OpenAiChatDictationProvider>();
            services.AddSingleton<SlidingWindowChatContextStrategy>();
            services.AddSingleton<IChatContextStrategy>(provider => provider.GetRequiredService<SlidingWindowChatContextStrategy>());
            services.AddScoped<IChatContextCheckpointStore, ChatContextCheckpointStore>();
            services.AddScoped<IChatContextStrategy, RollingSummaryChatContextStrategy>();
            services.AddScoped<ChatContextManager>();
            services.AddScoped<SessionChatHistoryProvider>();
            services.AddScoped<FinancialChatActivity>();
            services.AddSingleton<FinancialChatTurnCoordinator>();
            services.AddScoped<PublicWebSearch>();
            services.AddScoped<FinancialToolOutcomeTracker>();
            services.AddScoped<FinancialToolOutcomeAdapter>();
            services.Configure<OpenAiUsageOptions>(configuration.GetSection(OpenAiUsageOptions.SectionName));
            services.AddSingleton<AiWorkloadUsageRecorder>();
            services.AddScoped<AiUsageDashboardService>();
            services.AddHttpClient<IAiUsageProvider, OpenAiUsageProvider>(client => client.Timeout = TimeSpan.FromSeconds(8))
                .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
            services.AddScoped<FinancialChatProviderCatalog>();
            services.AddScoped<FinancialChatExecutionSelection>();
            services.Configure<OpenAIProviderOptions>(configuration.GetSection("Agent:OpenAI"));
            services.Configure<AzureOpenAIProviderOptions>(configuration.GetSection("Agent:AzureOpenAI"));
            services.AddScoped<IAgentProviderClientFactory, OpenAiAgentProvider>();
            services.AddScoped<IAgentProviderClientFactory, AzureOpenAiAgentProvider>();
            services.AddScoped<AgentProviderRegistry>();
            services.AddScoped<IAgentChatClientFactory, AgentChatClientFactory>();
            services.AddHostedService<ChatHistoryRetentionJob>();
            services.AddScoped<CapitecBankToolProvider>();
            services.AddScoped<IAgentToolProvider>(provider => provider.GetRequiredService<CapitecBankToolProvider>());
            services.AddScoped<IAgentToolProvider, CapitecBankAccountsToolProvider>();
            services.AddScoped<DiscoveryBankToolProvider>();
            services.AddScoped<IAgentToolProvider>(provider => provider.GetRequiredService<DiscoveryBankToolProvider>());
            services.AddScoped<IAgentToolProvider, DiscoveryBankAccountsToolProvider>();
            services.AddScoped<IAgentToolProvider, TransactionsToolProvider>();
            services.AddScoped<IAgentToolProvider, TransactionRulesToolProvider>();
            services.AddScoped<IAgentToolProvider, AccountsToolProvider>();
            services.AddScoped<IAgentToolProvider, CategorizationToolProvider>();
            services.AddScoped<IAgentToolProvider, BudgetToolProvider>();
            services.AddScoped<IAgentToolProvider, SavingsToolProvider>();
            services.AddScoped<IAgentToolProvider, SalaryToolProvider>();
            services.AddScoped<IAgentToolProvider, LoanToolProvider>();
            services.AddScoped<IAgentToolProvider, BenefitsToolProvider>();
            services.AddScoped<IAgentToolProvider, ReportsToolProvider>();
            services.AddScoped<IFinancialInsightsAgent, AgentRunnerService>();

            // Factory is scoped so it receives the scoped providers and history.
            services.AddScoped<IAgentToolAuthorizationPolicy, RoleAgentToolAuthorizationPolicy>();
            services.AddScoped<IAgentPermissionService, AgentPermissionService>();
            services.AddSingleton(provider => new AgentWriteProposalStore(provider.GetRequiredService<TimeProvider>()));
            services.AddScoped(provider => new FinancialChatWriteApprovalService(
                provider.GetRequiredService<AgentWriteProposalStore>(), provider.GetRequiredService<IAgentPermissionService>(),
                provider.GetServices<IAgentToolProvider>(),
                provider.GetRequiredService<IInteractiveAgentUserContext>(), provider.GetRequiredService<IUserSettingsService>(),
                provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<FinancialChatWriteApprovalService>>()));
            services.AddScoped<IAgentWriteApprovalGate>(provider => provider.GetRequiredService<FinancialChatWriteApprovalService>());
            services.AddScoped<AgentToolComposer>();
            services.AddScoped<FinancialDataAgentFactory>();
            services.AddScoped<FinancialAdvisorAgentFactory>();
            services.AddScoped<ExternalResearchAgentFactory>();
            services.AddScoped<ExternalResearchTool>();
            services.AddScoped<ZakaInsightsAgentFactory>();
            services.AddScoped<IHeadlessAgentRunner, HeadlessAgentRunner>();
            services.AddScoped<BudgetAnalysisAgent>();
            services.AddScoped<IBudgetAnalysisAgent, BudgetAnalysisAgentService>();

            return services;
        }
    }
}
