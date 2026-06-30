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
            var providerFilter = new DiscoveryBankTransactionFilter
            {
                AccountType = filter.AccountType,
                AccountNumbers = filter.AccountNumbers,
                FromDate = filter.FromDate,
                ToDate = filter.ToDate,
                Type = filter.Category,
                Details = filter.Description,
                CardNumberMasked = filter.CardReference,
                MinimumAmount = filter.MinimumAmount,
                MaximumAmount = filter.MaximumAmount,
                Sort = new DiscoveryBankTransactionSort
                {
                    SortBy = MapSort(filter.Sort.SortBy),
                    Direction = filter.Sort.Direction
                }
            };

            var transactions = await _bankService.GetTransactionsAsync(providerFilter, ct);
            var mappedTransactions = _mapper.Map<IReadOnlyList<ZInTransaction>>(transactions).ToList();
            var matchedIndexes = DiscoveryInternalTransferMatcher.FindMatchedIndexes(
                mappedTransactions
                    .Select((transaction, index) => new DiscoveryInternalTransferCandidate(
                        index,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Description,
                        transaction.MoneyIn ?? transaction.MoneyOut ?? 0m,
                        transaction.MoneyIn.HasValue))
                    .ToList());

            for (var index = 0; index < mappedTransactions.Count; index++)
            {
                if (matchedIndexes.Contains(index))
                {
                    mappedTransactions[index] = mappedTransactions[index] with
                    {
                        IsMatchedInternalTransfer = true
                    };
                }
            }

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
