using KMLabs.ZakaInsights.Application.Models.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends user notifications for newly created budget periods.
    /// </summary>
    public interface IBudgetPeriodNotificationService
    {
        /// <summary>
        /// Notifies affected users who have enabled budget period updates that their periods have started.
        /// </summary>
        /// <param name="createdPeriods">The budget periods that were created.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task NotifyBudgetPeriodsCreatedAsync(
            IReadOnlyList<CreatedBudgetPeriod> createdPeriods,
            CancellationToken ct = default);
    }
}
