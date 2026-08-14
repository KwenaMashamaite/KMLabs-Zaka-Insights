namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents one reportable budget item with calculated spending health.
    /// </summary>
    /// <param name="BudgetItemId">The budget-item identifier.</param>
    /// <param name="Name">The customer-facing budget-item name.</param>
    /// <param name="Target">The configured item target.</param>
    /// <param name="Spent">The amount spent in the item period.</param>
    /// <param name="Variance">The spent amount less the target.</param>
    /// <param name="UsagePercent">The percentage of the target used.</param>
    /// <param name="Status">The calculated spending status.</param>
    /// <param name="IsMinimumAmount">Whether the target is a minimum target.</param>
    /// <param name="Basis">The target basis shown with the item.</param>
    public sealed record BudgetReportItem(
        int BudgetItemId,
        string Name,
        decimal Target,
        decimal Spent,
        decimal Variance,
        decimal UsagePercent,
        BudgetReportStatus Status,
        bool IsMinimumAmount,
        string Basis);
}
