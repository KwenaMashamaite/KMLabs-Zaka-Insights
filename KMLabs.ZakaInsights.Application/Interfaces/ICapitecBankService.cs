using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Statements;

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
        /// <param name="options">The import choices supplied with the statement.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>A task that completes when the statement has been imported.</returns>
        Task ImportStatementAsync(
            Stream stream,
            StatementImportOptions? options = null,
            CancellationToken ct = default);

        /// <summary>
        /// Imports official Capitec PDF statements from the supplied files.
        /// </summary>
        /// <param name="files">The official Capitec PDF statements to import.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>The result for each submitted statement.</returns>
        Task<StatementImportBatchResult> ImportStatementsAsync(
            IReadOnlyCollection<StatementImportFile> files,
            CancellationToken ct = default);

        /// <summary>
        /// Gets Capitec accounts that have been imported.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Capitec account information.</returns>
        Task<IReadOnlyList<BankAccountInfo>> GetAccountsAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates an imported Capitec account.
        /// </summary>
        Task<BankAccountInfo> UpdateAccountAsync(
            string accountNumber,
            string name,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an imported account and its associated statement data.
        /// </summary>
        Task DeleteAccountAsync(string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Gets the current-month credit utilization for an imported account.
        /// </summary>
        Task<BankCreditUtilizationInfo> GetCreditUtilizationAsync(string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Sets the utilization target for an imported credit account.
        /// </summary>
        Task SetCreditUtilizationTargetAsync(string accountNumber, decimal targetPercent, CancellationToken ct = default);

        /// <summary>
        /// Gets imported Capitec transactions that match the supplied filter.
        /// </summary>
        /// <param name="filter">The transaction filter and sort options.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching imported transactions.</returns>
        Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionsAsync(
            CapitecBankTransactionFilter filter,
            CancellationToken ct = default);

        Task<CapitecBankTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            string descriptionOverride,
            CancellationToken ct = default);

        Task<CapitecBankTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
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
        /// Provides Capitec transaction categories for spend matching.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Capitec transaction categories.</returns>
        Task<IReadOnlyList<string>> GetTransactionCategoriesAsync(CancellationToken ct = default);

        /// <summary>
        /// Provides Capitec transaction descriptions for spend matching.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported Capitec transaction descriptions.</returns>
        Task<IReadOnlyList<string>> GetTransactionDescriptionsAsync(CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes Capitec data owned by an account.
        /// </summary>
        /// <param name="userId">The account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the Capitec data has been deleted.</returns>
        Task DeleteUserDataAsync(string userId, CancellationToken ct = default);
    }
}
