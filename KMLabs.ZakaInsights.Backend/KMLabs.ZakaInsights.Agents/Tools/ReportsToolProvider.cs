using KMLabs.ZakaInsights.Agents.Permissions;
using KMLabs.ZakaInsights.Agents.Permissions.Capabilities;
using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes calculated financial report data.</summary>
public sealed class ReportsToolProvider : IAgentToolProvider
{
    private readonly IReportsService _service;

    /// <summary>Initializes a new instance of the <see cref="ReportsToolProvider"/> class.</summary>
    /// <param name="service">The reporting service for the signed-in user.</param>
    public ReportsToolProvider(IReportsService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string CapabilityKey => ReportsCapability.Key;

    /// <inheritdoc />
    public IReadOnlyList<AgentTool> GetTools()
    {
        return [new AgentTool(ReportsCapability.Budget, ReportsCapability.Operations.BudgetSummary, AgentPermissionKind.Read, AIFunctionFactory.Create(GetBudgetReportAsync), new AgentToolPermissionRequirement(BudgetsCapability.Key, BudgetsCapability.Periods, BudgetsCapability.Operations.PeriodsView, AgentPermissionKind.Read), new AgentToolPermissionRequirement(BudgetsCapability.Key, BudgetsCapability.Items, BudgetsCapability.Operations.ItemsView, AgentPermissionKind.Read), new AgentToolPermissionRequirement(TransactionsCapability.Key, TransactionsCapability.Activity, TransactionsCapability.Operations.ActivitySummaries, AgentPermissionKind.Read), new AgentToolPermissionRequirement(SalaryCapability.Key, SalaryCapability.Payslips, SalaryCapability.Operations.PayslipsView, AgentPermissionKind.Read))];
    }

    [Description("Gets a calculated budget report for a selected period or month, optionally including bounded historical comparison periods.")]
    private async Task<string> GetBudgetReportAsync(
        [Description("Optional budget period identifier.")] int? budgetPeriodId = null,
        [Description("Optional date within the selected budget month.")] DateTime? budgetMonth = null,
        [Description("Whether to include comparison history.")] bool includeHistory = false,
        [Description("Number of newest historical periods to skip.")] int historyOffset = 0,
        [Description("Maximum historical periods to include, from 1 to 24.")] int historyLimit = 6,
        CancellationToken cancellationToken = default)
    {
        var report = await _service.GetBudgetReportAsync(
            budgetPeriodId,
            budgetMonth,
            includeHistory,
            historyOffset,
            historyLimit,
            cancellationToken);
        return JsonSerializer.Serialize(report);
    }
}
