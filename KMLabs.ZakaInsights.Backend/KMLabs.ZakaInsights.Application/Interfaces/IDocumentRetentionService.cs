namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Imports and retains password-protected source documents after verifying that protection is configured.
    /// </summary>
    public interface IDocumentRetentionService
    {
        /// <summary>
        /// Imports and retains a Capitec statement document.
        /// </summary>
        /// <param name="content">The statement content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and retained.</returns>
        Task ImportCapitecStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and retains a Discovery Bank statement document.
        /// </summary>
        /// <param name="content">The statement content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and retained.</returns>
        Task ImportDiscoveryStatementAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and retains a Discovery Bank transaction extract.
        /// </summary>
        /// <param name="content">The transaction extract content.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the transaction extract has been imported and retained.</returns>
        Task ImportDiscoveryTransactionsAsync(
            Stream content,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and retains a payslip document.
        /// </summary>
        /// <param name="content">The payslip content.</param>
        /// <param name="provider">The payslip provider.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the payslip has been imported and retained.</returns>
        Task ImportPaySlipAsync(
            Stream content,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default);

        /// <summary>
        /// Imports and retains an employer-provided benefit statement.
        /// </summary>
        /// <param name="content">The benefit statement content.</param>
        /// <param name="benefit">The selected benefit category.</param>
        /// <param name="provider">The provider that issued the statement.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="contentType">The file content type.</param>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>A task that completes when the statement has been imported and retained.</returns>
        Task ImportBenefitAsync(
            Stream content,
            string benefit,
            string provider,
            string fileName,
            string? contentType,
            CancellationToken ct = default);
    }
}
