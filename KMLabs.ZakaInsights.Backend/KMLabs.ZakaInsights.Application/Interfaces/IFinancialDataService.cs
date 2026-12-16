using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Categorization;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides financial account and transaction information across supported institutions.
    /// </summary>
    public interface IFinancialDataService
    {
        /// <summary>Runs a server-owned final validation and mutation against the same scoped store.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The operation to validate and apply.</param>
        /// <param name="isApplied">Determines whether the outcome should commit.</param>
        /// <param name="ct">Cancels the operation.</param>
        /// <returns>The operation outcome.</returns>
        Task<T> InCategoryWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>Runs a server-owned final validation and write with the same scoped transaction.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The server-owned validation and mutation callback.</param>
        /// <param name="isApplied">Determines whether the operation committed a business change.</param>
        /// <param name="ct">Cancels the operation and rolls back any uncommitted changes.</param>
        /// <returns>The outcome after the service commits or rolls back.</returns>
        Task<T> InTransferRuleWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>Runs a server-owned final validation and write with the same scoped transaction.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="provider">The selected financial provider.</param>
        /// <param name="write">The server-owned validation and mutation callback.</param>
        /// <param name="isApplied">Determines whether the operation committed a business change.</param>
        /// <param name="ct">Cancels the operation and rolls back any uncommitted changes.</param>
        /// <returns>The outcome after the service commits or rolls back.</returns>
        Task<T> InBankWriteTransactionAsync<T>(string provider, Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        /// <summary>
        /// Gets imported accounts for a financial institution.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported accounts for the provider.</returns>
        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(string provider, CancellationToken ct = default);

        /// <summary>
        /// Gets imported accounts across supported financial institutions.
        /// </summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The imported accounts across supported providers.</returns>
        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates the selected financial account.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="request">The account details to update.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated account.</returns>
        Task<ZInAccount> UpdateAccountAsync(
            string provider,
            string accountNumber,
            UpdateZInAccountRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an account and all information associated with it.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteAccountAsync(string provider, string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes imported statement data for an account and statement month.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="statementMonth">Any date in the statement month to delete.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteStatementAsync(
            string provider,
            string accountNumber,
            DateTime statementMonth,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the current-month credit utilization for an account.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The account's credit utilization information.</returns>
        Task<ZInCreditUtilization> GetCreditUtilizationAsync(
            string provider,
            string accountNumber,
            CancellationToken ct = default);

        /// <summary>
        /// Gets combined credit utilization across selected accounts.
        /// </summary>
        /// <param name="request">The accounts to include in the combined utilization calculation.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The combined credit utilization information.</returns>
        Task<ZInCreditUtilization> GetCombinedCreditUtilizationAsync(
            ZInCombinedCreditUtilizationRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Sets the utilization target for a credit account.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="accountNumber">The imported account number.</param>
        /// <param name="request">The utilization target.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated credit utilization information.</returns>
        Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string provider,
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Gets transactions and calculated summaries matching the supplied criteria.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="filter">The transaction filter.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions and summaries.</returns>
        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            string provider,
            ZInTransactionFilter filter,
            CancellationToken ct = default);

        /// <summary>
        /// Gets transactions and calculated summaries across selected providers.
        /// </summary>
        /// <param name="request">The multi-provider transaction query.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The matching transactions and summaries.</returns>
        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInMultiProviderTransactionQueryRequest request,
            CancellationToken ct = default);

        /// <summary>Gets the split family for an owned transaction without loading the account ledger.</summary>
        /// <param name="provider">The financial provider identifier.</param>
        /// <param name="transactionId">The imported transaction or one of its split children.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The owned parent transaction and its current split lines.</returns>
        Task<IReadOnlyList<ZInTransaction>> GetTransactionSplitAsync(
            string provider, int transactionId, CancellationToken ct = default);

        /// <summary>Splits an imported transaction into two or more reportable child transactions.</summary>
        Task<IReadOnlyList<ZInTransaction>> SaveTransactionSplitAsync(
            string provider,
            int transactionId,
            SaveZInTransactionSplitRequest request,
            CancellationToken ct = default);

        /// <summary>Updates an existing split child while preserving the parent's amount.</summary>
        Task<ZInTransaction> UpdateSplitTransactionAsync(
            string provider,
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default);

        /// <summary>Removes split children and restores the imported transaction to reporting.</summary>
        Task<ZInTransaction> RevertTransactionSplitAsync(
            string provider,
            int transactionId,
            CancellationToken ct = default);

        /// <summary>
        /// Sets a user-defined description override for a transaction.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The description override.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Clears a user-defined description override from a transaction.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their description overrides cleared.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default);

        /// <summary>Assigns a customer-defined name to a transaction.</summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The name and application scope.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<ZInTransaction> UpdateTransactionNameAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionNameRequest request,
            CancellationToken ct = default);

        /// <summary>Gets custom transaction categories shared across all financial providers.</summary>
        Task<IReadOnlyList<CustomTransactionCategory>> GetCustomTransactionCategoriesAsync(
            CancellationToken ct = default);

        /// <summary>Creates a custom transaction category shared across all financial providers.</summary>
        Task<CustomTransactionCategory> CreateCustomTransactionCategoryAsync(
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>Renames a shared custom transaction category and its provider assignments.</summary>
        Task<CustomTransactionCategory> UpdateCustomTransactionCategoryAsync(
            int categoryId,
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>Deletes a shared custom transaction category and clears its provider assignments.</summary>
        Task DeleteCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct = default);

        /// <summary>
        /// Sets a user-defined category override for a transaction.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="request">The provider category override.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<ZInTransaction> UpdateTransactionCategoryOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Clears a user-defined category override from a transaction.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="applyToMatchingTransactions">Whether matching existing transactions should have their category overrides cleared.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated transaction.</returns>
        Task<ZInTransaction> ClearTransactionCategoryOverrideAsync(
            string provider,
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default);

        /// <summary>Gets the recorded override history for a transaction.</summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="transactionId">The transaction identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The override changes in reverse chronological order.</returns>
        Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            string provider,
            int transactionId,
            CancellationToken ct = default);

        /// <summary>Gets all active category override rules that apply to future imported transactions.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The current user's rules across all financial providers.</returns>
        Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(
            CancellationToken ct = default);

        /// <summary>Removes a future category override rule without changing existing transactions.</summary>
        /// <param name="provider">The provider key that owns the rule.</param>
        /// <param name="ruleId">The provider rule identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteTransactionOverrideRuleAsync(
            string provider,
            int ruleId,
            CancellationToken ct = default);

        /// <summary>Gets saved transaction name assignments across all providers.</summary>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The current user's saved transaction name assignments.</returns>
        Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(
            CancellationToken ct = default);

        /// <summary>Updates a saved transaction name assignment.</summary>
        /// <param name="provider">The provider that owns the rule.</param>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="request">The revised name-rule values.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task UpdateTransactionNameRuleAsync(
            string provider,
            int ruleId,
            UpdateZInTransactionNameRuleRequest request,
            CancellationToken ct = default);

        /// <summary>Deletes a saved transaction name assignment.</summary>
        /// <param name="provider">The provider that owns the rule.</param>
        /// <param name="ruleId">The provider name-rule identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteTransactionNameRuleAsync(
            string provider,
            int ruleId,
            CancellationToken ct = default);

        /// <summary>Gets customer-defined transfer matching rules for the signed-in user.</summary>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The user's transfer rules.</returns>
        Task<IReadOnlyList<ZInTransferRule>> GetTransferRulesAsync(CancellationToken ct = default);

        /// <summary>Gets the built-in transfer matching rules and their current enabled state.</summary>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The system-defined transfer rules.</returns>
        Task<IReadOnlyList<ZInSystemTransferRule>> GetSystemTransferRulesAsync(
            CancellationToken ct = default);

        /// <summary>Creates a customer-defined transfer rule from selected transactions.</summary>
        /// <param name="request">The selected accounts, transactions, type, and application scope.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The created rule.</returns>
        Task<ZInTransferRule> CreateTransferRuleAsync(
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default);

        /// <summary>Updates a customer-defined transfer rule.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="request">The replacement rule definition.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        /// <returns>The updated rule.</returns>
        Task<ZInTransferRule> UpdateTransferRuleAsync(
            int ruleId,
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default);

        /// <summary>Deletes a customer-defined transfer rule.</summary>
        /// <param name="ruleId">The rule identifier.</param>
        /// <param name="ct">Stops the operation when cancellation is requested.</param>
        Task DeleteTransferRuleAsync(int ruleId, CancellationToken ct = default);
    }
}
