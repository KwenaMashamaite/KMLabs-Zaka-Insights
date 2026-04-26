using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides Capitec Bank business operations.
    /// </summary>
    public interface ICapitecBankService
    {
        /// <summary>
        /// Imports an official Capitec PDF statement from the supplied stream.
        /// </summary>
        /// <param name="stream">A readable stream containing the Capitec PDF statement.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>A task that completes when the statement has been imported.</returns>
        Task ImportStatementAsync(Stream stream, CancellationToken ct = default);

        /// <summary>
        /// Gets Capitec accounts that have been imported.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Capitec account information.</returns>
        Task<IReadOnlyList<BankAccountInfo>> GetAccountsAsync(CancellationToken ct = default);

        /// <summary>
        /// Gets imported Capitec transactions that match the supplied filter.
        /// </summary>
        /// <param name="filter">The transaction filter and sort options.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching imported transactions.</returns>
        Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionsAsync(
            CapitecBankTransactionFilter filter,
            CancellationToken ct = default);

        /// <summary>
        /// Gets Capitec transaction summaries that match the supplied filter.
        /// </summary>
        /// <param name="filter">The transaction filter used to calculate the summaries.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The calculated transaction summaries.</returns>
        Task<IReadOnlyList<TransactionSummary>> GetTransactionSummariesAsync(
            CapitecBankTransactionFilter filter,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes Capitec data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the Capitec data has been deleted.</returns>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
