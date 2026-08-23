namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Contains the spend values for one customer-managed top-level budget item.
    /// </summary>
    /// <param name="BudgetItemId">The budget-item identifier.</param>
    /// <param name="BudgetId">The owning budget identifier.</param>
    /// <param name="BudgetMonth">The month represented by the owning budget.</param>
    /// <param name="Name">The customer-facing budget-item name.</param>
    /// <param name="Target">The configured target.</param>
    /// <param name="Spent">The amount matched to the item.</param>
    /// <param name="IsMinimumAmount">Whether the target is a minimum target.</param>
    /// <param name="TransactionCategoryName">The optional matched transaction-category name.</param>
    public sealed record BudgetItemSpendSummary(
        int BudgetItemId,
        int BudgetId,
        DateTime BudgetMonth,
        string Name,
        decimal Target,
        decimal Spent,
        bool IsMinimumAmount,
        string? TransactionCategoryName);
}
