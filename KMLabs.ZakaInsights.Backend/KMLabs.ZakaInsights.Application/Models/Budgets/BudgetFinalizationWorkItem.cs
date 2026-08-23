namespace KMLabs.ZakaInsights.Application.Models.Budgets;

/// <summary>
/// Identifies one post-finalization operation to process for a user's budget.
/// </summary>
/// <param name="UserId">The owner of the finalized budget.</param>
/// <param name="BudgetId">The finalized budget identifier.</param>
/// <param name="WorkType">The operation performed for the finalized budget.</param>
public sealed record BudgetFinalizationWorkItem(
    string UserId,
    int BudgetId,
    BudgetFinalizationWorkType WorkType);

/// <summary>
/// Defines the independently retried operations triggered by budget finalization.
/// </summary>
public enum BudgetFinalizationWorkType
{
    /// <summary>
    /// Generates, persists and emails the finalized budget documents.
    /// </summary>
    DocumentDelivery,

    /// <summary>
    /// Sends the standalone budget finalization notification.
    /// </summary>
    Notification
}
