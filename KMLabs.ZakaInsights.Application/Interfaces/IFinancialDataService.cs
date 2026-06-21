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
        /// Gets transactions and calculated summaries matching the supplied criteria.
        /// </summary>
        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            string provider,
            ZInTransactionFilter filter,
            CancellationToken ct = default);
    }
}
