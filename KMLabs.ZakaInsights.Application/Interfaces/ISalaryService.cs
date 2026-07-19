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
        /// <returns>The identifier of the imported or replaced payslip.</returns>
        Task<int> ImportPaySlipAsync(Stream stream, string provider, CancellationToken ct = default);

        /// <summary>
        /// Gets the imported payslips for the current user.
        /// </summary>
        /// <param name="search">The optional search value.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported payslips.</returns>
        Task<IReadOnlyList<PaySlip>> GetPaySlipsAsync(string? search, CancellationToken ct = default);

        /// <summary>
        /// Gets an imported payslip for a specified salary month.
        /// </summary>
        /// <param name="salaryMonth">The salary month recorded on the payslip.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching payslip, or <see langword="null"/> when it has not been imported.</returns>
        Task<PaySlip?> GetPaySlipAsync(
            DateTime salaryMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Deletes an imported payslip for the current user.
        /// </summary>
        /// <param name="id">The payslip identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        Task DeletePaySlipAsync(int id, CancellationToken ct = default);
    }
}
