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

    [Description("Gets budget items with limits, current spend, remaining amounts, progress, rules, and owning budget. Filter by month or search the item and category names using natural customer wording.")]
    private async Task<string> GetBudgetItemsAsync(
        [Description("Optional date within the budget month.")] DateTime? budgetMonth = null,
        [Description("Optional budget item or category search text. Partial names, singular or plural wording, and takeout or takeaway wording are supported.")] string? searchText = null,
        CancellationToken cancellationToken = default)
    {
        var items = await _service.GetBudgetItemsAsync(budgetMonth, null, cancellationToken);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            items = items
                .Where(item => MatchesBudgetSearch(
                    item.Name,
                    item.TransactionCategoryName,
                    searchText))
                .ToList();
        }

        return JsonSerializer.Serialize(items);
    }

    [Description("Gets the available budget-period identifiers and dates.")]
    private async Task<string> GetBudgetPeriodsAsync(CancellationToken cancellationToken = default)
    {
        return JsonSerializer.Serialize(await _service.GetBudgetPeriodsAsync(cancellationToken));
    }

    [Description("Gets budget-item spending summaries across an inclusive budget-month range for comparisons and trends, optionally filtered by natural customer wording for the item or category.")]
    private async Task<string> GetBudgetItemSpendSummariesAsync(
        [Description("A date within the first budget month.")] DateTime fromBudgetMonth,
        [Description("A date within the final budget month.")] DateTime toBudgetMonth,
        [Description("Optional budget item or category search text. Partial names, singular or plural wording, and takeout or takeaway wording are supported.")] string? searchText = null,
        CancellationToken cancellationToken = default)
    {
        var summaries = await _service.GetBudgetItemSpendSummariesAsync(
            fromBudgetMonth,
            toBudgetMonth,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(searchText))
        {
            summaries = summaries
                .Where(summary => MatchesBudgetSearch(
                    summary.Name,
                    summary.TransactionCategoryName,
                    searchText))
                .ToList();
        }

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

    private static bool MatchesBudgetSearch(
        string itemName,
        string? categoryName,
        string searchText)
    {
        var searchTokens = Tokenize(searchText)
            .Where(token => token is not "budget" and not "item" and not "spending" and not "spend")
            .ToHashSet(StringComparer.Ordinal);

        if (searchTokens.Count == 0)
        {
            return true;
        }

        var candidateTokens = Tokenize($"{itemName} {categoryName}")
            .ToHashSet(StringComparer.Ordinal);

        return searchTokens.All(candidateTokens.Contains);
    }

    private static IEnumerable<string> Tokenize(string value)
    {
        var normalized = new string(value
            .Select(character => char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ')
            .ToArray());

        return normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(token => token is not "and" and not "or" and not "the")
            .Select(CanonicalizeToken);
    }

    private static string CanonicalizeToken(string token)
    {
        if (token is "takeout" or "takeouts" or "takeaway" or "takeaways")
        {
            return "takeaway";
        }

        if (token.Length > 3 && token.EndsWith('s') && !token.EndsWith("ss", StringComparison.Ordinal))
        {
            return token[..^1];
        }

        return token;
    }
}
