using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Documents;

namespace KMLabs.ZakaInsights.Application.Interfaces;

/// <summary>
/// Provides documents generated from the signed-in user's financial data.
/// </summary>
public interface IDocumentGenerationService
{
    /// <summary>
    /// Gets the documents available to the signed-in user.
    /// </summary>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>Metadata describing the available documents.</returns>
    Task<IReadOnlyList<GeneratedDocumentInfo>> GetAvailableDocumentsAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets a budget document for the signed-in user.
    /// </summary>
    /// <param name="documentId">The identifier of the document to generate.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>
    /// The stored or newly generated document content and file metadata. Finalized-budget documents are persisted;
    /// other eligible documents are generated for immediate delivery only.
    /// </returns>
    Task<GeneratedDocument> GenerateAsync(
        string documentId,
        BudgetReportType reportType = BudgetReportType.Standard,
        CancellationToken ct = default);

    /// <summary>
    /// Gets documents whose budget periods have closed and are eligible for automated delivery.
    /// </summary>
    Task<IReadOnlyList<GeneratedDocumentInfo>> GetDeliverableDocumentsAsync(CancellationToken ct = default);

    /// <summary>
    /// Gets a closed-period document for automated delivery, persisting it only when its budget is finalized.
    /// </summary>
    Task<GeneratedDocument> GenerateDeliverableAsync(
        string documentId,
        BudgetReportType reportType = BudgetReportType.Standard,
        CancellationToken ct = default);

    /// <summary>
    /// Gets and persists a report for a finalized budget, irrespective of calendar-month document visibility.
    /// </summary>
    /// <param name="budgetId">The finalized budget identifier.</param>
    /// <param name="reportType">The report template to generate.</param>
    /// <param name="ct">A token used to cancel the operation.</param>
    /// <returns>The stored or newly generated protected document.</returns>
    Task<GeneratedDocument> GenerateFinalizedAsync(
        int budgetId,
        BudgetReportType reportType = BudgetReportType.Standard,
        CancellationToken ct = default);
}
