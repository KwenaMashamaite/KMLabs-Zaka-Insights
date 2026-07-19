namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents an allocation within a budget together with its spend progress and matching rules.
    /// </summary>
    /// <param name="Id">The budget item identifier.</param>
    /// <param name="Name">The customer-facing item name.</param>
    /// <param name="Icon">The icon associated with the item.</param>
    /// <param name="Amount">The amount allocated to the item.</param>
    /// <param name="IsSystemGenerated">Whether the item is managed by the application.</param>
    /// <param name="IsRecurring">Whether the item recurs in future budgets.</param>
    /// <param name="IsMinimumAmount">Whether the amount is a minimum target instead of a maximum limit.</param>
    /// <param name="IsComponent">Whether the item contributes to a parent item.</param>
    /// <param name="ParentBudgetItemId">The optional parent item identifier.</param>
    /// <param name="ParentBudgetItemName">The optional parent item name.</param>
    /// <param name="ParentBudgetItemAmount">The optional parent item allocation.</param>
    /// <param name="ParentBudgetItemSpentAmount">The optional parent item spend.</param>
    /// <param name="BudgetId">The owning budget identifier.</param>
    /// <param name="BudgetMonth">The month represented by the owning budget.</param>
    /// <param name="BudgetAmount">The total amount available to the owning budget.</param>
    /// <param name="BudgetAllocatedAmount">The amount assigned across the owning budget's items.</param>
    /// <param name="BudgetAvailableAmount">The amount still available in the owning budget.</param>
    /// <param name="FromDate">The optional first date matched by the item.</param>
    /// <param name="ToDate">The optional last date matched by the item.</param>
    /// <param name="SpentAmount">The spend matched to the item.</param>
    /// <param name="RemainingAmount">The allocation remaining after matched spend.</param>
    /// <param name="TransactionCount">The number of matched transactions.</param>
    /// <param name="CreatedAtUtc">When the item was created in UTC.</param>
    /// <param name="TransactionCategoryId">The optional matched category identifier.</param>
    /// <param name="TransactionCategoryName">The optional matched category name.</param>
    /// <param name="Rules">The item's transaction matching rules.</param>
    /// <param name="Components">The child items included in or excluded from this item.</param>
    public sealed record BudgetItem(
        int Id,
        string Name,
        string Icon,
        decimal Amount,
        bool IsSystemGenerated,
        bool IsRecurring,
        bool IsMinimumAmount,
        bool IsComponent,
        int? ParentBudgetItemId,
        string? ParentBudgetItemName,
        decimal? ParentBudgetItemAmount,
        decimal? ParentBudgetItemSpentAmount,
        int? BudgetId,
        DateTime? BudgetMonth,
        decimal? BudgetAmount,
        decimal? BudgetAllocatedAmount,
        decimal? BudgetAvailableAmount,
        DateTime? FromDate,
        DateTime? ToDate,
        decimal SpentAmount,
        decimal RemainingAmount,
        int TransactionCount,
        DateTime CreatedAtUtc,
        int? TransactionCategoryId,
        string? TransactionCategoryName,
        IReadOnlyList<BudgetRule> Rules,
        IReadOnlyList<BudgetComponent> Components);
}
