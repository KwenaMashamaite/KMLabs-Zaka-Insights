using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces
{
    /// <summary>
    /// Imports payslips for a provider.
    /// </summary>
    internal interface IPaySlipImporter
    {
        /// <summary>
        /// Gets the supported payslip provider.
        /// </summary>
        PaySlipProvider Provider { get; }

        /// <summary>
        /// Imports the supplied payslip document.
        /// </summary>
        /// <param name="stream">The payslip document content.</param>
        /// <param name="userId">The owner of the imported payslip.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        /// <returns>The payslip identifier.</returns>
        Task<int> ImportAsync(
            Stream stream,
            string userId,
            CancellationToken ct = default);
    }
}
