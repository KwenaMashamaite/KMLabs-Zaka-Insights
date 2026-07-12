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
            KMLabs.ZakaInsights.DTOs.Documents.BudgetReportType reportType,
            CancellationToken ct = default);
    }
}
