namespace KMLabs.ZakaInsights.Application.Models.Budgets;

/// <summary>
/// Defines independently retried budget document and notification operations.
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
    Notification,

    /// <summary>
    /// Generates and emails a customer-selected finalized budget document.
    /// </summary>
    RequestedDocumentDelivery,

    /// <summary>
    /// Generates and emails a non-persisted interim budget report.
    /// </summary>
    InterimDocumentDelivery
}
