using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Statements;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides Capitec Bank business operations.
    /// </summary>
    public interface ICapitecBankService
    {
        /// <summary>Runs a server-owned final validation and write with the same scoped transaction.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The server-owned validation and mutation callback.</param>
        /// <param name="isApplied">Determines whether the operation committed a business change.</param>
        /// <param name="ct">Cancels the operation and rolls back any uncommitted changes.</param>
        /// <returns>The outcome after the service commits or rolls back.</returns>
        Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>
        /// Imports an official Capitec PDF statement from the supplied stream.
        /// </summary>
        /// <param name="stream">A readable stream containing the Capitec PDF statement.</param>
        /// <param name="ct">A token used to cancel the import operation.</param>
        /// <returns>A task that completes when the statement has been imported.</returns>
        Task ImportStatementAsync(
            Stream stream,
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
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="name">The account display name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated account information.</returns>
        Task<BankAccountInfo> UpdateAccountAsync(
            string accountNumber,
            string name,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an imported account and its associated statement data.
        /// </summary>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteAccountAsync(string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes imported statement data for an account and statement month.
        /// </summary>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="statementMonth">Any date in the statement month to delete.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteStatementAsync(
            string accountNumber,
            DateTime statementMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the current-month credit utilization for an imported account.
        /// </summary>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The account's credit utilization information.</returns>
        Task<BankCreditUtilizationInfo> GetCreditUtilizationAsync(string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Sets the utilization target for an imported credit account.
        /// </summary>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="targetPercent">The target utilization percentage.</param>
        /// <param name="ct">A token used to cancel the request.</param>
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

        /// <summary>Gets the split family for an owned transaction without loading the account ledger.</summary>
        /// <param name="transactionId">The imported transaction or one of its split children.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The owned parent transaction and its current split lines.</returns>
        Task<IReadOnlyList<CapitecBankTransaction>> GetTransactionSplitAsync(int transactionId, CancellationToken ct = default);

        /// <summary>Splits an authoritative imported transaction into independently managed children.</summary>
        /// <param name="transactionId">The imported parent transaction identifier.</param>
        /// <param name="children">The child descriptions, amounts and categories.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <param name="expectUnsplit">True to reject creation when the transaction already has split lines.</param>
        /// <returns>The created child transactions.</returns>
        Task<IReadOnlyList<CapitecBankTransaction>> SaveTransactionSplitAsync(
            int transactionId,
            IReadOnlyList<SaveZInTransactionSplitChildRequest> children,
            CancellationToken ct = default,
            bool expectUnsplit = false);

        /// <summary>Updates one child transaction while preserving its parent's split total and direction.</summary>
        /// <param name="transactionId">The split child transaction identifier.</param>
        /// <param name="request">The new child values.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated child transaction.</returns>
        Task<CapitecBankTransaction> UpdateSplitTransactionAsync(
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default);

        /// <summary>Removes every child transaction and makes the imported parent reportable again.</summary>
        /// <param name="transactionId">The imported parent transaction identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The restored parent transaction.</returns>
        Task<CapitecBankTransaction> RevertTransactionSplitAsync(
            int transactionId,
            CancellationToken ct = default);

        /// <summary>
        /// Sets a user-defined description override for an imported transaction.
        /// </summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="descriptionOverride">The description to use for display and matching.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should receive the same description override.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<CapitecBankTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            string descriptionOverride,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default);

        /// <summary>
        /// Clears a user-defined description override from an imported transaction.
        /// </summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their description overrides cleared.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<CapitecBankTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default);

        /// <summary>Assigns a customer-defined name to a Capitec transaction.</summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="name">The name to assign.</param>
        /// <param name="applyToMatchingTransactions">Whether existing transactions with the same description should receive the name.</param>
        /// <param name="applyToFutureTransactions">Whether future transactions with the same description should receive the name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<CapitecBankTransaction> UpdateTransactionNameAsync(
            int transactionId,
            string name,
            bool applyToMatchingTransactions = false,
            bool applyToFutureTransactions = false,
            CancellationToken ct = default);

        /// <summary>
        /// Creates a Capitec transaction category when it does not already exist.
        /// </summary>
        /// <param name="category">The transaction category name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The provider category name.</returns>
        Task<string> CreateTransactionCategoryAsync(
            string category,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the Capitec transaction categories created by the current user.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user-created provider categories.</returns>
        Task<IReadOnlyList<ZInProviderCategory>> GetCustomTransactionCategoriesAsync(
            CancellationToken ct = default);

        /// <summary>
        /// Renames a Capitec transaction category created by the current user.
        /// </summary>
        /// <param name="categoryId">The provider category identifier.</param>
        /// <param name="category">The revised category name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated provider category.</returns>
        Task<ZInProviderCategory> UpdateCustomTransactionCategoryAsync(
            int categoryId,
            string category,
            CancellationToken ct = default);

        /// <summary>
        /// Deletes a Capitec transaction category created by the current user.
        /// </summary>
        /// <param name="categoryId">The provider category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct = default);

        /// <summary>
        /// Sets a user-defined category override for an imported transaction.
        /// </summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="categoryOverride">The provider category to use for display and matching.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should receive the same override.</param>
        /// <param name="applyToFutureTransactions">Whether future imported transactions should receive the same override.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<CapitecBankTransaction> UpdateTransactionCategoryOverrideAsync(
            int transactionId,
            string categoryOverride,
            bool applyToMatchingTransactions = false,
            bool applyToFutureTransactions = false,
            CancellationToken ct = default);

        /// <summary>
        /// Clears a user-defined category override from an imported transaction.
        /// </summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their category overrides cleared.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<CapitecBankTransaction> ClearTransactionCategoryOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default);

        /// <summary>Gets the recorded override history for a transaction owned by the current user.</summary>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The override changes in reverse chronological order.</returns>
        Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            int transactionId,
            CancellationToken ct = default);

        /// <summary>Gets the active Capitec category override rules applied to future imported transactions.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The current user's active future override rules.</returns>
        Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(
            CancellationToken ct = default);

        /// <summary>Removes a Capitec future category override rule without changing existing transactions.</summary>
        /// <param name="ruleId">The provider rule identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteTransactionOverrideRuleAsync(int ruleId, CancellationToken ct = default);

        /// <summary>Gets saved Capitec transaction name assignments.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The current user's saved name assignments.</returns>
        Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(
            CancellationToken ct = default);

        /// <summary>Updates a saved Capitec transaction name assignment.</summary>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="name">The revised name.</param>
        /// <param name="applyToFutureTransactions">Whether future matching transactions should receive the name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task UpdateTransactionNameRuleAsync(
            int ruleId,
            string name,
            bool applyToFutureTransactions,
            CancellationToken ct = default);

        /// <summary>Deletes a saved Capitec transaction name assignment.</summary>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteTransactionNameRuleAsync(int ruleId, CancellationToken ct = default);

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
        /// <param name="includeOverrides">Include category names applied as transaction overrides.</param>
        /// <returns>The imported Capitec transaction categories.</returns>
        Task<IReadOnlyList<string>> GetTransactionCategoriesAsync(CancellationToken ct = default, bool includeOverrides = false);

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
