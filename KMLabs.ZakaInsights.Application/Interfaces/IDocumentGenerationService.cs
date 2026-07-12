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
    /// Generates a document for the signed-in user.
    /// </summary>
    /// <param name="documentId">The identifier of the document to generate.</param>
    /// <param name="ct">A token used to cancel the request.</param>
    /// <returns>The generated document content and file metadata.</returns>
    Task<GeneratedDocument> GenerateAsync(string documentId, CancellationToken ct = default);
}
