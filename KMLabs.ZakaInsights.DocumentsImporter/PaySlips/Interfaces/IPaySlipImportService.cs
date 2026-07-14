using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces
{
    /// <summary>
    /// Provides payslip import operations.
    /// </summary>
    public interface IPaySlipImportService
    {
        /// <summary>
        /// Imports a payslip using the requested provider.
        /// </summary>
        /// <param name="provider">The payslip provider.</param>
        /// <param name="stream">The payslip document content.</param>
        /// <param name="userId">The owner of the imported payslip.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        /// <returns>The payslip identifier.</returns>
        Task<int> ImportAsync(
            PaySlipProvider provider,
            Stream stream,
            string userId,
            CancellationToken ct = default);
    }
}
