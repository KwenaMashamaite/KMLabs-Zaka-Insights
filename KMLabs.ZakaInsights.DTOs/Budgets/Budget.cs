namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents a budget for a defined financial period.
    /// </summary>
    /// <param name="Id">The budget-period identifier.</param>
    /// <param name="Amount">The amount available to the budget.</param>
    /// <param name="PayDay">The configured salary pay day.</param>
    /// <param name="FromMonth">The first month covered by the budget.</param>
    /// <param name="ToMonth">The last month covered by the budget.</param>
    /// <param name="IsCommitted">Whether the budget has been confirmed.</param>
    /// <param name="IsFinalized">Whether the closed budget period is read-only.</param>
    /// <param name="Month">The month represented by this budget period.</param>
    /// <param name="PeriodStartDate">The first date included in the budget period.</param>
    /// <param name="PeriodEndDate">The last date included in the budget period.</param>
    /// <param name="AllocatedAmount">The amount assigned to budget items.</param>
    /// <param name="AvailableAmount">The amount still available for budget items.</param>
    /// <param name="BudgetItemCount">The number of budget items in the period.</param>
    public sealed record Budget(
        int Id,
        decimal Amount,
        int PayDay,
        DateTime FromMonth,
        DateTime ToMonth,
        bool IsCommitted,
        bool IsFinalized,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        decimal AllocatedAmount,
        decimal AvailableAmount,
        int BudgetItemCount);
}
