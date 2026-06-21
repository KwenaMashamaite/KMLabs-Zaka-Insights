using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Mapping;
using KMLabs.ZakaInsights.DTOs.Banking.Capitec;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.Domain.Providers;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal sealed class CapitecFinancialProviderAdapter : IFinancialProviderAdapter
    {
        private readonly ICapitecBankService _bankService;
        private readonly IMapper _mapper;

        public CapitecFinancialProviderAdapter(ICapitecBankService bankService, IMapper mapper)
        {
            _bankService = bankService;
            _mapper = mapper;
        }

        public FinancialProvider Provider => FinancialProviders.Capitec;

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
            var providerFilter = new CapitecBankTransactionFilter
            {
                AccountType = filter.AccountType,
                AccountNumbers = filter.AccountNumbers,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                Description = filter.Description,
                Classification = filter.Category,
                MinimumMoneyIn = filter.MinimumMoneyIn,
                MaximumMoneyIn = filter.MaximumMoneyIn,
                MinimumMoneyOut = filter.MinimumMoneyOut,
                MaximumMoneyOut = filter.MaximumMoneyOut,
                MinimumFee = filter.MinimumFee,
                MaximumFee = filter.MaximumFee,
                MinimumBalance = filter.MinimumBalance,
                MaximumBalance = filter.MaximumBalance,
                Sort = new CapitecBankTransactionSort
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

        private static CapitecBankTransactionSortBy MapSort(ZInTransactionSortBy sortBy)
        {
            return sortBy switch
            {
                ZInTransactionSortBy.Description => CapitecBankTransactionSortBy.Description,
                ZInTransactionSortBy.Category => CapitecBankTransactionSortBy.Classification,
                ZInTransactionSortBy.MoneyIn => CapitecBankTransactionSortBy.MoneyIn,
                ZInTransactionSortBy.MoneyOut or ZInTransactionSortBy.Amount => CapitecBankTransactionSortBy.MoneyOut,
                ZInTransactionSortBy.Fee => CapitecBankTransactionSortBy.Fee,
                ZInTransactionSortBy.Balance => CapitecBankTransactionSortBy.Balance,
                _ => CapitecBankTransactionSortBy.Date
            };
        }
    }
}
