namespace KMLabs.ZakaInsights.DTOs.Budgets
{
    /// <summary>
    /// Contains the budget data needed by reports clients.
    /// </summary>
    /// <param name="Periods">The lightweight available budget periods.</param>
    /// <param name="SelectedPeriodId">The selected budget-period identifier.</param>
    /// <param name="SelectedPeriodMonth">The month represented by the selected period.</param>
    /// <param name="SelectedPeriodItems">The calculated report rows for the selected period.</param>
    /// <param name="History">The optional calculated history rows.</param>
    /// <param name="HistoryTotalCount">The total number of available history periods.</param>
    public sealed record BudgetReport(
        IReadOnlyList<BudgetPeriodInfo> Periods,
        int? SelectedPeriodId,
        DateTime? SelectedPeriodMonth,
        IReadOnlyList<BudgetReportItem> SelectedPeriodItems,
        IReadOnlyList<BudgetReportHistoryRow> History,
        int HistoryTotalCount);
}
