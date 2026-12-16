using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes savings accounts, movements, contributions, goals, and targets.</summary>
public sealed class SavingsToolProvider : IAgentToolProvider
{
    private readonly ISavingsService _service;

    /// <summary>Initializes a new instance of the <see cref="SavingsToolProvider"/> class.</summary>
    /// <param name="service">The savings service for the signed-in user.</param>
    public SavingsToolProvider(ISavingsService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => SavingsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return
        [
            new AgentTool(SavingsCapability.Accounts, SavingsCapability.Operations.AccountsList, AgentPermissionKind.Read, AIFunctionFactory.Create(GetSavingsAccountsAsync), new AgentToolPermissionRequirement(AccountsCapability.Key, AccountsCapability.Portfolio, AccountsCapability.Operations.PortfolioList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Movement, SavingsCapability.Operations.MovementContributions, AgentPermissionKind.Read, AIFunctionFactory.Create(GetContributionsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Movement, SavingsCapability.Operations.MovementTransactions, AgentPermissionKind.Read, AIFunctionFactory.Create(GetAccountMovementsAsync), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivityList, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsView, AgentPermissionKind.Read, AIFunctionFactory.Create(GetGoalsAsync)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsHistory, AgentPermissionKind.Read, AIFunctionFactory.Create(GetGoalsAsOfAsync), new AgentToolPermissionRequirement(SavingsCapability.Key, SavingsCapability.Goals, SavingsCapability.Operations.GoalsView, AgentPermissionKind.Read)),
            new AgentTool(SavingsCapability.Goals, SavingsCapability.Operations.GoalsTargets, AgentPermissionKind.Read, AIFunctionFactory.Create(GetTargetsAsync))
        ];
    }

    [Description("Gets accounts marked as savings accounts, including provider, account, and balance information.")]
    private async Task<string> GetSavingsAccountsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetSavingsAccountsAsync(cancellationToken));
    }

    [Description("Gets imported money-in transactions recorded as savings contributions.")]
    private async Task<string> GetContributionsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetContributionsAsync(cancellationToken));
    }

    [Description("Gets imported credits, debits, and fees that changed savings-account balances.")]
    private async Task<string> GetAccountMovementsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetAccountMovementsAsync(cancellationToken));
    }

    [Description("Gets all savings goals with balances, allocations, progress, dates, status, and targets.")]
    private async Task<string> GetGoalsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetGoalsAsync(cancellationToken));
    }

    [Description("Gets savings goals and allocations as they stood on a specified date.")]
    private async Task<string> GetGoalsAsOfAsync(
        [Description("The inclusive historical date for goal balances.")] DateTime asOfDate,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetGoalsAsOfAsync(asOfDate, cancellationToken));
    }

    [Description("Gets all savings targets with amounts, progress, dates, and related goal information.")]
    private async Task<string> GetTargetsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetTargetsAsync(cancellationToken));
    }
}
