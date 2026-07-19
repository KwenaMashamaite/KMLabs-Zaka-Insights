using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Documents.Enums;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Stores application documents and provides them for later viewing or download.
    /// </summary>
    public interface IDocumentService
    {
        /// <summary>
        /// Saves a document for the current user and protects it with the configured document password.
        /// </summary>
        /// <param name="content">The document content.</param>
        /// <param name="originalFileName">The original file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="documentType">The document type.</param>
        /// <param name="documentFolder">The document type folder.</param>
        /// <param name="provider">The provider folder segment.</param>
        /// <param name="documentMonth">The document month used for storage layout.</param>
        /// <param name="ct">A token used to cancel the save operation.</param>
        /// <returns>The stored document identifier.</returns>
        Task<int> SaveAsync(
            Stream content,
            string originalFileName,
            string? contentType,
            DocumentType documentType,
            string documentFolder,
            string provider,
            DateTime documentMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Gets a protected document owned by the current user and prepares it for delivery.
        /// </summary>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The document content prepared for delivery.</returns>
        Task<DocumentDownload> GetAsync(int documentId, CancellationToken ct = default);

        /// <summary>
        /// Deletes documents owned by the current user.
        /// </summary>
        /// <param name="documentIds">The document identifiers to delete.</param>
        /// <param name="ct">A token used to cancel the delete operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task DeleteAsync(IReadOnlyCollection<int> documentIds, CancellationToken ct = default);
    }
}
