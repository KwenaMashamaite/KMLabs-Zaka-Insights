using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Models;
using KMLabs.ZakaInsights.Agents.Services;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using AgentRunContext = KMLabs.ZakaInsights.Agents.Services.AgentRunContext;

namespace KMLabs.ZakaInsights.Agents.Factories;

/// <summary>Executes stateless agent definitions using the host-configured provider.</summary>
public sealed class HeadlessAgentRunner : IHeadlessAgentRunner
{
    private readonly FinancialChatProviderCatalog _catalog;
    private readonly AgentProviderRegistry _providers;
    private readonly ILoggerFactory _loggerFactory;
    private readonly IServiceProvider _services;

    /// <summary>Creates the headless runner independently of any interactive provider selection.</summary>
    /// <param name="catalog">The host's catalog and default provider selection.</param>
    /// <param name="providers">The registered inference adapters.</param>
    /// <param name="loggerFactory">The logger factory used by the agent framework.</param>
    /// <param name="services">The scoped services available to the agent framework.</param>
    public HeadlessAgentRunner(FinancialChatProviderCatalog catalog, AgentProviderRegistry providers,
        ILoggerFactory loggerFactory, IServiceProvider services)
    {
        _catalog = catalog;
        _providers = providers;
        _loggerFactory = loggerFactory;
        _services = services;
    }

    /// <inheritdoc />
    public async Task<string> RunAsync(string name, string description, string instructions, string task,
        IReadOnlyList<AITool> tools, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        using var origin = AgentRunContext.BeginSystem();
        var selection = _catalog.Host;
        var provider = _providers.GetRequired(selection.Provider!);
        var model = selection.Model ?? throw new InvalidOperationException("The headless assistant model is not configured.");
        var client = provider.Create(new AgentProviderClientRequest(model, false, false, false, selection.Reasoning));
        var agent = client.AsAIAgent(
            new ChatClientAgentOptions
            {
                Name = name,
                Description = description,
                ChatOptions = new ChatOptions
                {
                    Instructions = $"{instructions}\n\n{AgentRunContext.InstructionsForCurrentRun()}",
                    Tools = tools.ToList()
                },
                AllowConcurrentInvocation = false
            },
            _loggerFactory,
            _services);
        var session = await agent.CreateSessionAsync(cancellationToken: ct);
        var result = await agent.RunAsync(new ChatMessage(ChatRole.User, task), session, cancellationToken: ct);
        return result.Text?.Trim() ?? string.Empty;
    }
}
