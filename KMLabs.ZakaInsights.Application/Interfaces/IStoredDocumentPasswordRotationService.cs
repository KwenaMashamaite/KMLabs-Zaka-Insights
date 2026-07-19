namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Updates retained source-document protection when a customer changes their document password.
    /// </summary>
    internal interface IStoredDocumentPasswordRotationService
    {
        /// <summary>
        /// Reprotects all retained documents owned by the signed-in user.
        /// </summary>
        /// <param name="currentPassword">The current password, or <see langword="null"/> when setting it for the first time.</param>
        /// <param name="newPassword">The new document password.</param>
        /// <param name="reprotectExistingDocuments">Whether existing retained documents should be reprotected with the new password.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes after retained document protection metadata and content are updated.</returns>
        Task RotateAsync(
            string? currentPassword,
            string newPassword,
            bool reprotectExistingDocuments,
            CancellationToken ct = default);
    }
}
