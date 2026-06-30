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

        public async Task<ZInAccount> UpdateAccountAsync(
            string accountNumber,
            UpdateZInAccountRequest request,
            CancellationToken ct)
        {
            var account = await _bankService.UpdateAccountAsync(accountNumber, request.Name, ct);
            return _mapper.Map<ZInAccount>(new ProviderAccountSource(Provider.Key, account));
        }

        public Task DeleteAccountAsync(string accountNumber, CancellationToken ct) =>
            _bankService.DeleteAccountAsync(accountNumber, ct);

        public async Task<ZInCreditUtilization> GetCreditUtilizationAsync(string accountNumber, CancellationToken ct) =>
            ToUtilization(await _bankService.GetCreditUtilizationAsync(accountNumber, ct));

        public async Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct)
        {
            await _bankService.SetCreditUtilizationTargetAsync(accountNumber, request.TargetPercent, ct);
            return await GetCreditUtilizationAsync(accountNumber, ct);
        }

        private static ZInCreditUtilization ToUtilization(KMLabs.ZakaInsights.DTOs.Banking.Common.BankCreditUtilizationInfo source)
        {
            var targetAmount = source.TargetPercent.HasValue
                ? source.CreditLimit * source.TargetPercent.Value / 100m
                : (decimal?)null;
            return new ZInCreditUtilization(
                source.CreditLimit,
                source.TargetPercent,
                source.Points.Select(point => new ZInCreditUtilizationPoint(
                    point.Date,
                    point.UtilizedAmount,
                    source.CreditLimit,
                    targetAmount)).ToList());
        }

        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInTransactionFilter filter,
            CancellationToken ct)
        {
            var providerFilter = new CapitecBankTransactionFilter
            {
                AccountType = NormalizeAccountType(filter.AccountType),
                AccountNumbers = filter.AccountNumbers,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                Description = filter.Description,
                Classification = filter.Category,
                MinimumMoneyIn = filter.Flow == ZInTransactionFlow.MoneyIn
                    ? filter.MinimumAmount ?? 0.01m
                    : filter.MinimumMoneyIn,
                MaximumMoneyIn = filter.Flow == ZInTransactionFlow.MoneyIn
                    ? filter.MaximumAmount
                    : filter.MaximumMoneyIn,
                MinimumMoneyOut = filter.Flow == ZInTransactionFlow.MoneyOut
                    ? filter.MinimumAmount ?? 0.01m
                    : filter.MinimumMoneyOut,
                MaximumMoneyOut = filter.Flow == ZInTransactionFlow.MoneyOut
                    ? filter.MaximumAmount
                    : filter.MaximumMoneyOut,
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
            var mappedTransactions = _mapper.Map<IReadOnlyList<ZInTransaction>>(transactions);
            return FinancialTransactionQueryProcessor.Process(mappedTransactions, filter);
        }

        public async Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct)
        {
            var transaction = await _bankService.UpdateTransactionDescriptionOverrideAsync(
                transactionId,
                request.Description,
                ct);

            return _mapper.Map<ZInTransaction>(transaction);
        }

        public async Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            CancellationToken ct)
        {
            var transaction = await _bankService.ClearTransactionDescriptionOverrideAsync(transactionId, ct);
            return _mapper.Map<ZInTransaction>(transaction);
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

        private static string? NormalizeAccountType(string? accountType)
        {
            return !string.IsNullOrWhiteSpace(accountType) &&
                (accountType.Contains("transa", StringComparison.OrdinalIgnoreCase) ||
                 accountType.Contains("main", StringComparison.OrdinalIgnoreCase))
                    ? "transa"
                    : accountType;
        }
    }
}
