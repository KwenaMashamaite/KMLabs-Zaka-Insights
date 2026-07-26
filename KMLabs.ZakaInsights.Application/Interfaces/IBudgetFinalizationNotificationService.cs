namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Sends the standalone notification confirming that a budget period was finalized.
/// </summary>
public interface IBudgetFinalizationNotificationService
{
    /// <summary>
    /// Notifies the current user that the specified budget was finalized when that notification type is enabled.
    /// </summary>
    /// <param name="budgetId">The finalized budget identifier.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    Task NotifyAsync(int budgetId, CancellationToken ct = default);
}
