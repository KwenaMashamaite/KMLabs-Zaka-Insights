namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Generates and delivers the latest closed budget period document.
    /// </summary>
    public interface IBudgetDocumentDeliveryService
    {
        /// <summary>
        /// Delivers the latest closed budget document to each eligible user.
        /// </summary>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The number of documents delivered.</returns>
        Task<int> DeliverLatestClosedPeriodsAsync(CancellationToken ct = default);

        /// <summary>
        /// Delivers a selected document to the signed-in user's registered email address.
        /// </summary>
        /// <param name="documentId">The identifier of the document to deliver.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task DeliverAsync(
            string documentId,
            CancellationToken ct = default);

        /// <summary>
        /// Validates and queues a selected document for background delivery to the signed-in user.
        /// </summary>
        /// <param name="documentId">The identifier of the document to deliver.</param>
        /// <param name="ct">A token used to cancel validation and queue publication.</param>
        Task QueueAsync(
            string documentId,
            CancellationToken ct = default);

        /// <summary>
        /// Generates and persists the budget report for a finalized budget, then emails it when the
        /// user has enabled generated report emails.
        /// </summary>
        /// <param name="budgetId">The finalized budget identifier.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task DeliverFinalizedAsync(int budgetId, CancellationToken ct = default);

        /// <summary>
        /// Generates a non-persisted progress report for a validated budget and emails it to the
        /// signed-in user's registered address.
        /// </summary>
        /// <param name="budgetId">The budget identifier captured when the request was queued.</param>
        /// <param name="reportThrough">The inclusive reporting date captured when the request was queued.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        Task DeliverInterimAsync(
            int budgetId,
            DateTime reportThrough,
            CancellationToken ct = default);

        /// <summary>
        /// Validates and queues a non-persisted progress report for the active budget.
        /// </summary>
        /// <param name="ct">A token used to cancel validation and queue publication.</param>
        Task QueueCurrentAsync(CancellationToken ct = default);
    }
}
