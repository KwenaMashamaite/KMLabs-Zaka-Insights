using KMLabs.ZakaInsights.Application.Models.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Creates budget periods that have become active.
    /// </summary>
    public interface IBudgetPeriodAutomationService
    {
        /// <summary>
        /// Creates active budget periods for committed salary allocations.
        /// </summary>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The created budget periods and whether an active salary period exists.</returns>
        Task<BudgetPeriodCreationResult> CreateStartedBudgetPeriodsAsync(CancellationToken ct = default);
    }
}
