using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.Extensions.AI;
using System.ComponentModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Tools;

/// <summary>Exposes budget plans, progress, periods, and supporting transactions.</summary>
public sealed class BudgetToolProvider : IAgentToolProvider
{
    private readonly IBudgetService _service;

    /// <summary>Initializes a new instance of the <see cref="BudgetToolProvider"/> class.</summary>
    /// <param name="service">The budget service for the signed-in user.</param>
    public BudgetToolProvider(IBudgetService service)
    {
        _service = service;
    }

    /// <inheritdoc />
    public string ProviderName => "Budgets";

    /// <inheritdoc />
    public IReadOnlyList<AIFunction> GetTools()
    {
        return
        [
            AIFunctionFactory.Create(GetBudgetsAsync),
            AIFunctionFactory.Create(GetBudgetItemsAsync),
            AIFunctionFactory.Create(GetBudgetPeriodsAsync),
            AIFunctionFactory.Create(GetBudgetItemSpendSummariesAsync),
            AIFunctionFactory.Create(GetBudgetPeriodProposalAsync),
            AIFunctionFactory.Create(GetBudgetItemTransactionsAsync)
        ];
    }

    [Description("Gets all budget periods with income, allocated amounts, remaining amounts, dates, and finalization state.")]
    private async Task<string> GetBudgetsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetsAsync(cancellationToken));
    }

    [Description("Gets every budget item with its identifier, customer-facing name, category, limit, current spend, remaining amount, progress, matching rules, and owning budget. Supply a month to inspect one budget period; omit it to inspect all available periods. Resolve the user's wording from the returned names and categories.")]
    private async Task<string> GetBudgetItemsAsync(
        [Description("Optional date within the budget month.")] DateTime? budgetMonth = null,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(
            await _service.GetBudgetItemsAsync(budgetMonth, null, cancellationToken));
    }

    [Description("Gets the available budget-period identifiers and dates.")]
    private async Task<string> GetBudgetPeriodsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetPeriodsAsync(cancellationToken));
    }

    [Description("Gets every budget item's identifier, actual name, category, target, and spend across an inclusive budget-month range. Use this complete result to resolve the requested item and compare any number of periods.")]
    private async Task<string> GetBudgetItemSpendSummariesAsync(
        [Description("A date within the first budget month.")] DateTime fromBudgetMonth,
        [Description("A date within the final budget month.")] DateTime toBudgetMonth,
        CancellationToken cancellationToken = default)
    {
        var summaries = await _service.GetBudgetItemSpendSummariesAsync(
            fromBudgetMonth,
            toBudgetMonth,
            cancellationToken);
        return JsonSerializer.Serialize(summaries);
    }

    [Description("Gets the payslip-backed income proposal available for a new budget month.")]
    private async Task<string> GetBudgetPeriodProposalAsync(
        [Description("A date within the proposed budget month.")] DateTime budgetMonth,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetPeriodProposalAsync(budgetMonth, cancellationToken));
    }

    [Description("Gets the imported transactions contributing to one budget item's spending total.")]
    private async Task<string> GetBudgetItemTransactionsAsync(
        [Description("The budget item identifier returned by the budget items tool.")] int budgetItemId,
        CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetItemTransactionsAsync(budgetItemId, cancellationToken));
    }

}
