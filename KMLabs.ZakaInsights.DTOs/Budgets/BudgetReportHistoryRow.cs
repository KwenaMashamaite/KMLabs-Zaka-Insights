namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Represents the calculated result for one budget period in report history.
    /// </summary>
    /// <param name="BudgetId">The budget-period identifier.</param>
    /// <param name="Month">The budget month.</param>
    /// <param name="PeriodStartDate">The first date in the budget period.</param>
    /// <param name="PeriodEndDate">The last date in the budget period.</param>
    /// <param name="Target">The total target across reportable items.</param>
    /// <param name="Spent">The total spend across reportable items.</param>
    /// <param name="Variance">The spent amount less the total target.</param>
    /// <param name="UsagePercent">The percentage of the total target used.</param>
    /// <param name="BudgetCount">The number of reportable items included.</param>
    /// <param name="Status">The calculated period spending status.</param>
    public sealed record BudgetReportHistoryRow(
        int BudgetId,
        DateTime Month,
        DateTime PeriodStartDate,
        DateTime PeriodEndDate,
        decimal Target,
        decimal Spent,
        decimal Variance,
        decimal UsagePercent,
        int BudgetCount,
        BudgetReportStatus Status);
}
