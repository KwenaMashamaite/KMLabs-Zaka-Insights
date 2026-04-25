using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides Discovery Bank business operations.
    /// </summary>
    public interface IDiscoveryBankService
    {
        /// <summary>
        /// Imports an official Discovery Bank PDF statement from the supplied stream.
        /// </summary>
        /// <param name="stream">A readable stream containing the Discovery Bank PDF statement.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>A task that completes when the statement has been imported.</returns>
        Task ImportStatementAsync(Stream stream, CancellationToken ct = default);

        /// <summary>
        /// Gets transactions by account number
        /// </summary>
        /// <param name="accountNumber">The account number to search for.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transactions imported for the account.</returns>
        Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsByAccountNumberAsync(
            string accountNumber,
            CancellationToken ct = default);

        /// <summary>
        /// Get transactions by account type across all accounts
        /// </summary>
        /// <param name="accountType">The account type to search within.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The transactions imported for the account.</returns>
        Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsByAccountTypeAsync(
            string accountType,
            CancellationToken ct = default);
    }
}
