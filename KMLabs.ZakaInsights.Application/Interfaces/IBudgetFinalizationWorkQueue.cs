using KMLabs.ZakaInsights.Application.Models.Budgets;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Queues post-finalization document generation and notification work outside the request flow.
/// </summary>
public interface IBudgetFinalizationWorkQueue
{
    /// <summary>
    /// Queues a finalized budget for background processing.
    /// </summary>
    /// <param name="workItem">The finalized budget work item.</param>
    void Enqueue(BudgetFinalizationWorkItem workItem);

    /// <summary>
    /// Waits for the next finalized budget that requires background processing.
    /// </summary>
    /// <param name="ct">A token used to stop waiting.</param>
    /// <returns>The next queued work item.</returns>
    ValueTask<BudgetFinalizationWorkItem> DequeueAsync(CancellationToken ct = default);
}
