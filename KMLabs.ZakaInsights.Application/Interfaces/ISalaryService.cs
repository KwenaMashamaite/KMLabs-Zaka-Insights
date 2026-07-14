using KMLabs.ZakaInsights.DTOs.Salary;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides salary operations.
    /// </summary>
    public interface ISalaryService
    {
        /// <summary>
        /// Imports a payslip for the current user.
        /// </summary>
        /// <param name="stream">The payslip document content.</param>
        /// <param name="provider">The payslip provider.</param>
        /// <param name="ct">A token used to cancel the import.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task ImportPaySlipAsync(Stream stream, string provider, CancellationToken ct = default);

        /// <summary>
        /// Gets the imported payslips for the current user.
        /// </summary>
        /// <param name="search">The optional search value.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported payslips.</returns>
        Task<IReadOnlyList<PaySlip>> GetPaySlipsAsync(string? search, CancellationToken ct = default);
    }
}
