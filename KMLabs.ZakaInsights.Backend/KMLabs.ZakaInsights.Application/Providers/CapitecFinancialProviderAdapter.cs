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
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            _bankService.InWriteTransactionAsync(write, isApplied, ct);

        private readonly ICapitecBankService _bankService;
        private readonly IMapper _mapper;
        private readonly IUserSettingsService _userSettingsService;

        public CapitecFinancialProviderAdapter(
            ICapitecBankService bankService,
            IMapper mapper,
            IUserSettingsService userSettingsService)
        {
            _bankService = bankService;
            _mapper = mapper;
            _userSettingsService = userSettingsService;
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

        public Task DeleteStatementAsync(string accountNumber, DateTime statementMonth, CancellationToken ct) =>
            _bankService.DeleteStatementAsync(accountNumber, statementMonth, ct);

        public async Task<ZInCreditUtilization> GetCreditUtilizationAsync(string accountNumber, CancellationToken ct) =>
            _mapper.Map<ZInCreditUtilization>(await _bankService.GetCreditUtilizationAsync(accountNumber, ct));

        public async Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct)
        {
            await _bankService.SetCreditUtilizationTargetAsync(accountNumber, request.TargetPercent, ct);
            return await GetCreditUtilizationAsync(accountNumber, ct);
        }

        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInTransactionFilter filter,
            CancellationToken ct)
        {
            var providerFilter = new CapitecBankTransactionFilter
            {
                IncludeSplitParents = true,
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
            var internalTransferMatchingEnabled = await _userSettingsService
                .IsInternalTransferMatchingEnabledAsync(ct);
            var unprocessedTransactionsEnabled = await _userSettingsService
                .IsUnprocessedTransactionsEnabledAsync(ct);

            return FinancialTransactionQueryProcessor.Process(
                mappedTransactions,
                filter,
                internalTransferMatchingEnabled ? MatchInternalTransfers : null,
                unprocessedTransactionsEnabled);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransaction>> GetTransactionSplitAsync(int transactionId, CancellationToken ct)
        {
            var records = await _bankService.GetTransactionSplitAsync(transactionId, ct);
            return _mapper.Map<IReadOnlyList<ZInTransaction>>(records);
        }

        public async Task<IReadOnlyList<ZInTransaction>> SaveTransactionSplitAsync(
            int transactionId,
            SaveZInTransactionSplitRequest request,
            CancellationToken ct)
        {
            var children = await _bankService.SaveTransactionSplitAsync(transactionId, request.Children, ct, request.ExpectUnsplit);
            return _mapper.Map<IReadOnlyList<ZInTransaction>>(children);
        }

        public async Task<ZInTransaction> UpdateSplitTransactionAsync(
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct) =>
            _mapper.Map<ZInTransaction>(await _bankService.UpdateSplitTransactionAsync(transactionId, request, ct));

        public async Task<ZInTransaction> RevertTransactionSplitAsync(
            int transactionId,
            CancellationToken ct) =>
            _mapper.Map<ZInTransaction>(await _bankService.RevertTransactionSplitAsync(transactionId, ct));

        public async Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct)
        {
            var transaction = await _bankService.UpdateTransactionDescriptionOverrideAsync(
                transactionId,
                request.Description,
                request.ApplyToMatchingTransactions,
                ct);

            return _mapper.Map<ZInTransaction>(transaction);
        }

        public async Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions,
            CancellationToken ct)
        {
            var transaction = await _bankService.ClearTransactionDescriptionOverrideAsync(
                transactionId,
                applyToMatchingTransactions,
                ct);
            return _mapper.Map<ZInTransaction>(transaction);
        }

        public async Task<ZInTransaction> UpdateTransactionNameAsync(
            int transactionId,
            UpdateZInTransactionNameRequest request,
            CancellationToken ct)
        {
            var transaction = await _bankService.UpdateTransactionNameAsync(
                transactionId,
                request.Name,
                request.ApplyToMatchingTransactions,
                request.ApplyToFutureTransactions,
                ct);

            return _mapper.Map<ZInTransaction>(transaction);
        }

        public Task<string> CreateProviderCategoryAsync(
            CreateZInProviderCategoryRequest request,
            CancellationToken ct)
        {
            return _bankService.CreateTransactionCategoryAsync(request.Category, ct);
        }

        public Task<IReadOnlyList<ZInProviderCategory>> GetCustomProviderCategoriesAsync(
            CancellationToken ct)
        {
            return _bankService.GetCustomTransactionCategoriesAsync(ct);
        }

        public Task<ZInProviderCategory> UpdateCustomProviderCategoryAsync(
            int categoryId,
            UpdateZInProviderCategoryRequest request,
            CancellationToken ct)
        {
            return _bankService.UpdateCustomTransactionCategoryAsync(
                categoryId,
                request.Category,
                ct);
        }

        public Task DeleteCustomProviderCategoryAsync(
            int categoryId,
            CancellationToken ct)
        {
            return _bankService.DeleteCustomTransactionCategoryAsync(categoryId, ct);
        }

        public async Task<ZInTransaction> UpdateTransactionCategoryOverrideAsync(
            int transactionId,
            UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct)
        {
            var transaction = await _bankService.UpdateTransactionCategoryOverrideAsync(
                transactionId,
                request.Category,
                request.ApplyToMatchingTransactions,
                request.ApplyToFutureTransactions,
                ct);

            return _mapper.Map<ZInTransaction>(transaction);
        }

        public async Task<ZInTransaction> ClearTransactionCategoryOverrideAsync(
            int transactionId,
            bool applyToMatchingTransactions,
            CancellationToken ct)
        {
            var transaction = await _bankService.ClearTransactionCategoryOverrideAsync(
                transactionId,
                applyToMatchingTransactions,
                ct);
            return _mapper.Map<ZInTransaction>(transaction);
        }

        public Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            int transactionId,
            CancellationToken ct) =>
            _bankService.GetTransactionOverrideHistoryAsync(transactionId, ct);

        public Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(
            CancellationToken ct) =>
            _bankService.GetTransactionOverrideRulesAsync(ct);

        public Task DeleteTransactionOverrideRuleAsync(int ruleId, CancellationToken ct) =>
            _bankService.DeleteTransactionOverrideRuleAsync(ruleId, ct);

        public Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(
            CancellationToken ct) =>
            _bankService.GetTransactionNameRulesAsync(ct);

        public Task UpdateTransactionNameRuleAsync(
            int ruleId,
            UpdateZInTransactionNameRuleRequest request,
            CancellationToken ct) =>
            _bankService.UpdateTransactionNameRuleAsync(
                ruleId,
                request.Name,
                request.ApplyToFutureTransactions,
                ct);

        public Task DeleteTransactionNameRuleAsync(int ruleId, CancellationToken ct) =>
            _bankService.DeleteTransactionNameRuleAsync(ruleId, ct);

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

        private static IReadOnlyList<TransferMatchPair> MatchInternalTransfers(
            IReadOnlyList<ZInTransaction> transactions)
        {
            return CapitecInternalTransferMatcher.FindPairs(
                transactions
                    .Select((transaction, index) => new CapitecInternalTransferCandidate(
                        index,
                        transaction.AccountNumber,
                        transaction.Date,
                        transaction.Description,
                        Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? 0m),
                        transaction.MoneyIn.HasValue))
                    .ToList());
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
