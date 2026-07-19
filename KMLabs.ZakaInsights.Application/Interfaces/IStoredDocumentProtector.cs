namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Protects retained source documents with a customer's document password.
    /// </summary>
    public interface IStoredDocumentProtector
    {
        /// <summary>
        /// Protects document content before it is written to persistent storage.
        /// </summary>
        /// <param name="content">The unprotected document content.</param>
        /// <param name="contentType">The document content type.</param>
        /// <param name="password">The customer's document password.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The protected content to persist.</returns>
        byte[] Protect(byte[] content, string contentType, string password, CancellationToken ct = default);

        /// <summary>
        /// Prepares protected content for an authenticated customer download.
        /// </summary>
        /// <param name="content">The protected stored content.</param>
        /// <param name="contentType">The document content type.</param>
        /// <param name="password">The customer's document password.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The downloadable document content.</returns>
        byte[] PrepareForDownload(
            byte[] content,
            string contentType,
            string password,
            CancellationToken ct = default);

        /// <summary>
        /// Reprotects existing content after the customer changes the document password.
        /// </summary>
        /// <param name="content">The existing stored content.</param>
        /// <param name="contentType">The document content type.</param>
        /// <param name="currentPassword">The current password, or <see langword="null"/> for legacy plaintext.</param>
        /// <param name="newPassword">The new document password.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The content protected with the new password.</returns>
        byte[] Reprotect(
            byte[] content,
            string contentType,
            string? currentPassword,
            string newPassword,
            CancellationToken ct = default);
    }
}
