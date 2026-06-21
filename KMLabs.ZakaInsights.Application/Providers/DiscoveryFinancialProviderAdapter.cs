using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.DTOs.Banking.Discovery;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal sealed class DiscoveryFinancialProviderAdapter : IFinancialProviderAdapter
    {
        private readonly IDiscoveryBankService _bankService;
        private readonly IMapper _mapper;

        public DiscoveryFinancialProviderAdapter(IDiscoveryBankService bankService, IMapper mapper)
        {
            _bankService = bankService;
            _mapper = mapper;
        }

        public FinancialProvider Provider => FinancialProviders.Discovery;

        public async Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct)
        {
            var accounts = await _bankService.GetAccountsAsync(ct);
            return accounts
                .Select(account => _mapper.Map<ZInAccount>(new ProviderAccountSource(Provider.Key, account)))
                .ToList();
        }

        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInTransactionFilter filter,
            CancellationToken ct)
        {
            var providerFilter = new DiscoveryBankTransactionFilter
            {
                AccountType = filter.AccountType,
                AccountNumbers = filter.AccountNumbers,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                Type = filter.Category,
                Details = filter.Description,
                CardNumberMasked = filter.CardReference,
                IsCredit = filter.Flow switch
                {
                    ZInTransactionFlow.MoneyIn => true,
                    ZInTransactionFlow.MoneyOut => false,
                    _ => null
                },
                MinimumAmount = filter.MinimumAmount,
                MaximumAmount = filter.MaximumAmount,
                Sort = new DiscoveryBankTransactionSort
                {
                    SortBy = MapSort(filter.Sort.SortBy),
                    Direction = filter.Sort.Direction
                }
            };

            var transactions = await _bankService.GetTransactionsAsync(providerFilter, ct);
            var summaries = await _bankService.GetTransactionSummariesAsync(providerFilter, ct);

            return new ZInTransactionQueryResult(
                _mapper.Map<IReadOnlyList<ZInTransaction>>(transactions),
                summaries);
        }

        private static DiscoveryBankTransactionSortBy MapSort(ZInTransactionSortBy sortBy)
        {
            return sortBy switch
            {
                ZInTransactionSortBy.Description => DiscoveryBankTransactionSortBy.Details,
                ZInTransactionSortBy.Category => DiscoveryBankTransactionSortBy.Type,
                ZInTransactionSortBy.Amount or ZInTransactionSortBy.MoneyIn or ZInTransactionSortBy.MoneyOut => DiscoveryBankTransactionSortBy.Amount,
                ZInTransactionSortBy.Flow => DiscoveryBankTransactionSortBy.IsCredit,
                _ => DiscoveryBankTransactionSortBy.Date
            };
        }
    }
}
