using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <inheritdoc />
public sealed class AgentChatClientFactory(
    FinancialChatProviderCatalog catalog,
    AgentProviderRegistry providers,
    ILogger<AgentChatClientFactory> logger,
    FinancialChatExecutionSelection? selection = null,
    AiWorkloadUsageRecorder? usage = null) : IAgentChatClientFactory
{
    /// <inheritdoc />
    public IChatClient Create() => CreateClient(
        hosted: false, singleAttempt: false, selection?.IsInteractiveTurn == true ? "Interactive specialist" : "Background assistant");

    /// <inheritdoc />
    public IChatClient CreateInteractive() => CreateClient(hosted: false, singleAttempt: true, "Financial Chat");

    /// <inheritdoc />
    public IChatClient CreateHostedToolsClient() => CreateClient(hosted: true, singleAttempt: false, "Hosted web research");

    /// <inheritdoc />
    public bool SupportsPublicWebSearch()
    {
        var chosen = GetChoice();
        return providers.Find(chosen.Provider)?.SupportsPublicWebSearch(chosen.Model ?? "") == true;
    }

    private IChatClient CreateClient(bool hosted, bool singleAttempt, string workload)
    {
        var chosen = GetChoice();
        var provider = providers.GetRequired(chosen.Provider!);
        var model = chosen.Model ?? throw new InvalidOperationException("The assistant model is not configured.");
        var selected = selection?.Current is not null;
        var client = provider.Create(new AgentProviderClientRequest(model, hosted, selected || singleAttempt, selected, chosen.Reasoning));
        return usage is null ? client : new UsageReportingChatClient(client, usage, provider.Key, model, workload, logger);
    }

    private FinancialChatProviderChoice GetChoice() => selection?.Current ?? catalog.Host;
}
