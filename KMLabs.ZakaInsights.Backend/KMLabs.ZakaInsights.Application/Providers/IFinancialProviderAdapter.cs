using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal interface IFinancialProviderAdapter
    {
        /// <summary>Runs a server-owned final validation and write with the same scoped transaction.</summary>
        /// <typeparam name="T">The type of the write outcome.</typeparam>
        /// <param name="write">The server-owned validation and mutation callback.</param>
        /// <param name="isApplied">Determines whether the operation committed a business change.</param>
        /// <param name="ct">Cancels the operation and rolls back any uncommitted changes.</param>
        /// <returns>The outcome after the service commits or rolls back.</returns>
        Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct);

        FinancialProvider Provider { get; }

        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct);

        Task<ZInAccount> UpdateAccountAsync(
            string accountNumber,
            UpdateZInAccountRequest request,
            CancellationToken ct);

        Task DeleteAccountAsync(string accountNumber, CancellationToken ct);

        Task DeleteStatementAsync(string accountNumber, DateTime statementMonth, CancellationToken ct);

        Task<ZInCreditUtilization> GetCreditUtilizationAsync(string accountNumber, CancellationToken ct);

        Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct);

        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInTransactionFilter filter,
            CancellationToken ct);

        /// <summary>Gets the split family for an owned transaction without loading the account ledger.</summary>
        /// <param name="transactionId">The imported transaction or one of its split children.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The owned parent transaction and its current split lines.</returns>
        Task<IReadOnlyList<ZInTransaction>> GetTransactionSplitAsync(int transactionId, CancellationToken ct);

        Task<IReadOnlyList<ZInTransaction>> SaveTransactionSplitAsync(
            int transactionId,
            SaveZInTransactionSplitRequest request,
            CancellationToken ct);

        Task<ZInTransaction> UpdateSplitTransactionAsync(
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct);

        Task<ZInTransaction> RevertTransactionSplitAsync(
            int transactionId,
            CancellationToken ct);

        Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct);

        Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions,
            CancellationToken ct);

        Task<ZInTransaction> UpdateTransactionNameAsync(
            int transactionId,
            UpdateZInTransactionNameRequest request,
            CancellationToken ct);

        Task<string> CreateProviderCategoryAsync(
            CreateZInProviderCategoryRequest request,
            CancellationToken ct);

        Task<IReadOnlyList<ZInProviderCategory>> GetCustomProviderCategoriesAsync(
            CancellationToken ct);

        Task<ZInProviderCategory> UpdateCustomProviderCategoryAsync(
            int categoryId,
            UpdateZInProviderCategoryRequest request,
            CancellationToken ct);

        Task DeleteCustomProviderCategoryAsync(
            int categoryId,
            CancellationToken ct);

        Task<ZInTransaction> UpdateTransactionCategoryOverrideAsync(
            int transactionId,
            UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct);

        Task<ZInTransaction> ClearTransactionCategoryOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions,
            CancellationToken ct);

        Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            int transactionId,
            CancellationToken ct);

        Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(CancellationToken ct);

        Task DeleteTransactionOverrideRuleAsync(int ruleId, CancellationToken ct);

        Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(CancellationToken ct);

        Task UpdateTransactionNameRuleAsync(
            int ruleId,
            UpdateZInTransactionNameRuleRequest request,
            CancellationToken ct);

        Task DeleteTransactionNameRuleAsync(int ruleId, CancellationToken ct);
    }
}
