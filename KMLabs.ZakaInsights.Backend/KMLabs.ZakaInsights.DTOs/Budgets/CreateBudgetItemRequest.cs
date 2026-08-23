namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Provides the values and matching rules required to create a budget item.
    /// </summary>
    /// <param name="Name">The customer-facing budget item name.</param>
    /// <param name="Amount">The amount allocated to the budget item.</param>
    /// <param name="BudgetId">The owning budget identifier.</param>
    /// <param name="BudgetMonth">The month represented by the owning budget.</param>
    /// <param name="FromDate">The optional first date matched by the item.</param>
    /// <param name="ToDate">The optional last date matched by the item.</param>
    /// <param name="IsRecurring">Whether the item should recur in future budgets.</param>
    /// <param name="IsMinimumAmount">Whether the amount is a minimum target instead of a maximum limit.</param>
    /// <param name="TransactionCategoryId">The optional category matched by the item.</param>
    /// <param name="Rules">The transaction matching rules.</param>
    /// <param name="ComponentBudgetItemIds">The included child budget item identifiers.</param>
    /// <param name="ExcludedComponentBudgetItemIds">The excluded child budget item identifiers.</param>
    /// <param name="Icon">The optional icon name.</param>
    public sealed record CreateBudgetItemRequest(
        string Name,
        decimal Amount,
        int BudgetId,
        DateTime BudgetMonth,
        DateTime? FromDate,
        DateTime? ToDate,
        bool IsRecurring,
        bool IsMinimumAmount,
        int? TransactionCategoryId,
        IReadOnlyList<CreateBudgetRuleRequest> Rules,
        IReadOnlyList<int> ComponentBudgetItemIds,
        IReadOnlyList<int> ExcludedComponentBudgetItemIds,
        string? Icon = null);
}
