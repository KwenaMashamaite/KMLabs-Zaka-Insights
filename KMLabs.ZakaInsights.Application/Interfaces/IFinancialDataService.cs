using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides financial account and transaction information across supported institutions.
    /// </summary>
    public interface IFinancialDataService
    {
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

        /// <summary>
        /// Creates a transaction category for the selected financial provider.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="request">The provider category to create.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The provider category name.</returns>
        Task<string> CreateProviderCategoryAsync(
            string provider,
            CreateZInProviderCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Gets the transaction categories created by the current user for a financial provider.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The user-created provider categories.</returns>
        Task<IReadOnlyList<ZInProviderCategory>> GetCustomProviderCategoriesAsync(
            string provider,
            CancellationToken ct = default);

        /// <summary>
        /// Renames a user-created transaction category for a financial provider.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="categoryId">The provider category identifier.</param>
        /// <param name="request">The revised provider category.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated provider category.</returns>
        Task<ZInProviderCategory> UpdateCustomProviderCategoryAsync(
            string provider,
            int categoryId,
            UpdateZInProviderCategoryRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Deletes a user-created transaction category for a financial provider.
        /// </summary>
        /// <param name="provider">The financial provider name.</param>
        /// <param name="categoryId">The provider category identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task DeleteCustomProviderCategoryAsync(
            string provider,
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
    }
}
