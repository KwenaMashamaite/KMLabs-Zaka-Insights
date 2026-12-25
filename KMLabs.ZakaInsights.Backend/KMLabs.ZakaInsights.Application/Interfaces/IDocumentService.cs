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
        /// Saves a generated document under a stable key and protects it with the configured document password.
        /// </summary>
        /// <param name="content">The unprotected generated document content.</param>
        /// <param name="originalFileName">The customer-facing file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="documentType">The generated document type.</param>
        /// <param name="documentFolder">The document type folder.</param>
        /// <param name="provider">The provider folder segment for document types that retain provider-specific storage.</param>
        /// <param name="documentMonth">The document month used to select its storage hierarchy.</param>
        /// <param name="storageKey">The stable key identifying this generated document.</param>
        /// <param name="ct">A token used to cancel the save operation.</param>
        /// <returns>The existing or newly stored document identifier.</returns>
        Task<int> SaveGeneratedAsync(
            Stream content,
            string originalFileName,
            string? contentType,
            DocumentType documentType,
            string documentFolder,
            string provider,
            DateTime documentMonth,
            string storageKey,
            CancellationToken ct = default);

        /// <summary>
        /// Protects generated content for immediate delivery without persisting it.
        /// </summary>
        /// <param name="content">The unprotected generated document content.</param>
        /// <param name="fileName">The customer-facing file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the protection operation.</param>
        /// <returns>The protected document prepared for delivery.</returns>
        Task<DocumentDownload> ProtectGeneratedAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Gets a generated document owned by the current user using its stable storage key.
        /// </summary>
        /// <param name="storageKey">The stable generated-document key.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The document prepared for delivery, or <see langword="null"/> when it has not been stored.</returns>
        Task<DocumentDownload?> GetByStorageKeyAsync(
            string storageKey,
            CancellationToken ct = default);

        /// <summary>
        /// Gets a protected document owned by the current user and prepares it for delivery.
        /// </summary>
        /// <param name="documentId">The document identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The document content prepared for delivery.</returns>
        Task<DocumentDownload> GetAsync(int documentId, CancellationToken ct = default);

        /// <summary>
        /// Gets the retained payslips, bank statements and car finance statements available to the current user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>Available retained document metadata ordered from newest to oldest.</returns>
        Task<IReadOnlyList<StoredDocumentInfo>> GetStoredDocumentsAsync(
            CancellationToken ct = default);

        /// <summary>
        /// Gets the identifiers of stored documents that are owned by the current user and still exist in storage.
        /// </summary>
        /// <param name="documentIds">The document identifiers to check.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The identifiers whose metadata and stored files are both available.</returns>
        Task<IReadOnlySet<int>> GetAvailableIdsAsync(
            IReadOnlyCollection<int> documentIds,
            CancellationToken ct = default);

        /// <summary>
        /// Deletes documents owned by the current user.
        /// </summary>
        /// <param name="documentIds">The document identifiers to delete.</param>
        /// <param name="ct">A token used to cancel the delete operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task DeleteAsync(IReadOnlyCollection<int> documentIds, CancellationToken ct = default);
    }
}
