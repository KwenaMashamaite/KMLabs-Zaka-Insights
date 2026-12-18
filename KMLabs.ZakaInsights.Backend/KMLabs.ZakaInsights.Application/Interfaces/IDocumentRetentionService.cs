namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Imports source documents after verifying that a document password has been set.
    /// Retains a protected copy only when enabled for that document type.
    /// </summary>
    public interface IDocumentRetentionService
    {
        /// <summary>
        /// Imports and optionally retains a Capitec statement document.
        /// </summary>
        /// <param name="content">The statement content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and any enabled retention completed.</returns>
        Task ImportCapitecStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and optionally retains a Discovery Bank statement document.
        /// </summary>
        /// <param name="content">The statement content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and any enabled retention completed.</returns>
        Task ImportDiscoveryStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and optionally retains a Discovery Bank transaction extract.
        /// </summary>
        /// <param name="content">The transaction extract content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the transaction extract has been imported and any enabled retention completed.</returns>
        Task ImportDiscoveryTransactionsAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and optionally retains a payslip document.
        /// </summary>
        /// <param name="content">The payslip content.</param>
        /// <param name="provider">The payslip provider.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the payslip has been imported and any enabled retention completed.</returns>
        Task ImportPaySlipAsync(
            Stream content,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and optionally retains an employer-provided benefit statement.
        /// </summary>
        /// <param name="content">The benefit statement content.</param>
        /// <param name="benefit">The selected benefit category.</param>
        /// <param name="provider">The provider that issued the statement.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and any enabled retention completed.</returns>
        Task ImportBenefitAsync(
            Stream content,
            string benefit,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default);
    }
}
