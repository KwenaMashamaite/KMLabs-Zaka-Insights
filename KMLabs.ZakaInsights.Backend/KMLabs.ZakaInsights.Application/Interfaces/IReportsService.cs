using KMLabs.ZakaInsights.DTOs.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides calculated budget reporting data for API clients.
    /// </summary>
    public interface IReportsService
    {
        /// <summary>
        /// Gets the selected-period budget report and optionally its period history.
        /// </summary>
        /// <param name="budgetPeriodId">The optional selected budget-period identifier.</param>
        /// <param name="budgetMonth">The optional month represented by the selected period.</param>
        /// <param name="includeHistory">Whether to calculate a bounded page of history periods.</param>
        /// <param name="historyOffset">The number of newest history periods to skip.</param>
        /// <param name="historyLimit">The maximum number of history periods to return.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The calculated report data.</returns>
        Task<BudgetReport> GetBudgetReportAsync(
            int? budgetPeriodId,
            DateTime? budgetMonth,
            bool includeHistory,
            int historyOffset,
            int historyLimit,
            CancellationToken ct = default);
    }
}
