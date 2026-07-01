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
        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(string provider, CancellationToken ct = default);

        /// <summary>
        /// Gets imported accounts across supported financial institutions.
        /// </summary>
        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct = default);

        /// <summary>
        /// Updates the selected financial account.
        /// </summary>
        Task<ZInAccount> UpdateAccountAsync(
            string provider,
            string accountNumber,
            UpdateZInAccountRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an account and all information associated with it.
        /// </summary>
        Task DeleteAccountAsync(string provider, string accountNumber, CancellationToken ct = default);

        /// <summary>
        /// Gets the current-month credit utilization for an account.
        /// </summary>
        Task<ZInCreditUtilization> GetCreditUtilizationAsync(
            string provider,
            string accountNumber,
            CancellationToken ct = default);

        /// <summary>
        /// Gets combined credit utilization across selected accounts.
        /// </summary>
        Task<ZInCreditUtilization> GetCombinedCreditUtilizationAsync(
            ZInCombinedCreditUtilizationRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Sets the utilization target for a credit account.
        /// </summary>
        Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string provider,
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct = default);

        /// <summary>
        /// Gets transactions and calculated summaries matching the supplied criteria.
        /// </summary>
        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            string provider,
            ZInTransactionFilter filter,
            CancellationToken ct = default);

        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInMultiProviderTransactionQueryRequest request,
            CancellationToken ct = default);

        Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct = default);

        Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            CancellationToken ct = default);
    }
}
