using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal interface IFinancialProviderAdapter
    {
        FinancialProvider Provider { get; }

        Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct);

        Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInTransactionFilter filter,
            CancellationToken ct);
    }
}
