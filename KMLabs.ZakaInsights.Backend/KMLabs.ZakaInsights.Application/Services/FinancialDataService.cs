using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;
using KMLabs.ZakaInsights.DTOs.Categorization;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class FinancialDataService : IFinancialDataService
    {
        /// <inheritdoc />
        public async Task<T> InCategoryWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct)
        {
            using var scope = new TransactionScope(TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted }, TransactionScopeAsyncFlowOption.Enabled);
            var result = await write(ct);
            if (isApplied(result))
            {
                scope.Complete();
            }

            return result;
        }

        /// <inheritdoc />
        public Task<T> InBankWriteTransactionAsync<T>(string provider, Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            GetProvider(provider).InWriteTransactionAsync(write, isApplied, ct);

        /// <inheritdoc />
        public Task<T> InTransferRuleWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            _transferRuleService.InWriteTransactionAsync(write, isApplied, ct);

        private readonly IReadOnlyDictionary<string, IFinancialProviderAdapter> _providers;
        private readonly ISavingsService _savingsService;
        private readonly IUserSettingsService _userSettingsService;
        private readonly ICustomTransactionCategoryService _customTransactionCategoryService;
        private readonly ITransferRuleService _transferRuleService;

        /// <summary>
        /// Creates a new financial data service.
        /// </summary>
        /// <param name="providers">The registered financial provider adapters.</param>
        /// <param name="savingsService">The savings data service.</param>
        /// <param name="userSettingsService">The user settings service.</param>
        /// <param name="customTransactionCategoryService">The shared custom transaction category service.</param>
        /// <param name="transferRuleService">The service that manages customer-defined transfer rules.</param>
        public FinancialDataService(
            IEnumerable<IFinancialProviderAdapter> providers,
            ISavingsService savingsService,
            IUserSettingsService userSettingsService,
            ICustomTransactionCategoryService customTransactionCategoryService,
            ITransferRuleService transferRuleService)
        {
            _providers = providers.ToDictionary(
                provider => provider.Provider.Key,
                StringComparer.OrdinalIgnoreCase);
            _savingsService = savingsService;
            _userSettingsService = userSettingsService;
            _customTransactionCategoryService = customTransactionCategoryService;
            _transferRuleService = transferRuleService;
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(
            string provider,
            CancellationToken ct = default)
        {
            return GetProvider(provider).GetAccountsAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInAccount>> GetAccountsAsync(CancellationToken ct = default)
        {
            var accounts = new List<ZInAccount>();
            foreach (var provider in _providers.Values)
            {
                accounts.AddRange(await provider.GetAccountsAsync(ct));
            }

            return accounts
                .OrderBy(account => account.Provider)
                .ThenBy(account => account.Name)
                .ThenBy(account => account.AccountNumber)
                .ToList();
        }

        /// <inheritdoc />
        public Task<ZInAccount> UpdateAccountAsync(
            string provider,
            string accountNumber,
            UpdateZInAccountRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateAccountAsync(accountNumber, request, ct);
        }

        /// <inheritdoc />
        public async Task DeleteAccountAsync(string provider, string accountNumber, CancellationToken ct = default)
        {
            using var scope = new TransactionScope(
                TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
                TransactionScopeAsyncFlowOption.Enabled);

            await _savingsService.DeleteAccountDataAsync(accountNumber, ct);
            await GetProvider(provider).DeleteAccountAsync(accountNumber, ct);
            scope.Complete();
        }

        /// <inheritdoc />
        public Task DeleteStatementAsync(
            string provider,
            string accountNumber,
            DateTime statementMonth,
            CancellationToken ct = default)
        {
            return GetProvider(provider).DeleteStatementAsync(accountNumber, statementMonth, ct);
        }

        /// <inheritdoc />
        public Task<ZInCreditUtilization> GetCreditUtilizationAsync(
            string provider,
            string accountNumber,
            CancellationToken ct = default) =>
            GetProvider(provider).GetCreditUtilizationAsync(accountNumber, ct);

        /// <inheritdoc />
        public async Task<ZInCreditUtilization> GetCombinedCreditUtilizationAsync(
            ZInCombinedCreditUtilizationRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var accountReferences = request.Accounts
                .Where(account => !string.IsNullOrWhiteSpace(account.Provider) &&
                    !string.IsNullOrWhiteSpace(account.AccountNumber))
                .DistinctBy(account => $"{account.Provider}:{account.AccountNumber}", StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (accountReferences.Count == 0)
                throw new InvalidOperationException("No credit accounts were supplied for utilization.");

            var accountUtilizations = new List<ZInCreditUtilization>(accountReferences.Count);
            foreach (var account in accountReferences)
            {
                accountUtilizations.Add(await GetProvider(account.Provider)
                    .GetCreditUtilizationAsync(account.AccountNumber, ct));
            }

            var combinedCreditLimit = accountUtilizations.Sum(utilization => utilization.CreditLimit);
            var dates = accountUtilizations
                .SelectMany(utilization => utilization.Points)
                .Select(point => point.Date.Date)
                .Distinct()
                .OrderBy(date => date)
                .ToList();

            var points = dates.Select(date =>
                {
                    var matchingPoints = accountUtilizations
                        .Select(utilization => utilization.Points
                            .FirstOrDefault(point => point.Date.Date == date))
                        .Where(point => point != null)
                        .Select(point => point!)
                        .ToList();

                    return new ZInCreditUtilizationPoint(
                        date,
                        matchingPoints.Sum(point => point.UtilizedAmount),
                        combinedCreditLimit,
                        null);
                })
                .ToList();

            return new ZInCreditUtilization(combinedCreditLimit, null, points);
        }

        /// <inheritdoc />
        public Task<ZInCreditUtilization> SetCreditUtilizationTargetAsync(
            string provider,
            string accountNumber,
            UpdateZInUtilizationTargetRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).SetCreditUtilizationTargetAsync(accountNumber, request, ct);
        }

        /// <inheritdoc />
        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            string provider,
            ZInTransactionFilter filter,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            var result = await GetProvider(provider).QueryTransactionsAsync(filter, ct);
            var rules = (await _transferRuleService.GetAsync(ct))
                .Where(rule => rule.Type == Domain.Financial.TransferRuleType.InterAccount &&
                    string.Equals(rule.SourceProvider, provider, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (rules.Count == 0)
            {
                return result;
            }

            return FinancialTransactionQueryProcessor.Process(
                result.Transactions,
                new ZInTransactionFilter(),
                transactions => UserTransferRuleMatcher.FindMatchedIndexes(transactions, rules));
        }

        /// <inheritdoc />
        public async Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            ZInMultiProviderTransactionQueryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var transactions = new List<ZInTransaction>();
            foreach (var query in request.Queries)
            {
                if (string.IsNullOrWhiteSpace(query.Provider))
                {
                    continue;
                }

                var result = await GetProvider(query.Provider)
                    .QueryTransactionsAsync(query.Filter, ct);
                transactions.AddRange(result.Transactions);
            }

            var crossBankTransferMatchingEnabled = await _userSettingsService
                .IsCrossBankTransferMatchingEnabledAsync(ct);
            var unprocessedTransactionsEnabled = await _userSettingsService
                .IsUnprocessedTransactionsEnabledAsync(ct);
            var transferRules = await _transferRuleService.GetAsync(ct);

            var interAccountRules = transferRules
                .Where(rule => rule.Type == Domain.Financial.TransferRuleType.InterAccount)
                .ToList();
            var crossBankRules = transferRules
                .Where(rule => rule.Type == Domain.Financial.TransferRuleType.CrossBank)
                .ToList();

            return FinancialTransactionQueryProcessor.Process(
                transactions,
                new ZInTransactionFilter(),
                interAccountRules.Count == 0
                    ? null
                    : candidateTransactions => UserTransferRuleMatcher.FindMatchedIndexes(
                        candidateTransactions,
                        interAccountRules),
                unprocessedTransactionsEnabled,
                candidateTransactions =>
                {
                    var matchedIndexes = crossBankTransferMatchingEnabled
                        ? CrossBankTransferMatcher.FindMatchedIndexes(candidateTransactions).ToHashSet()
                        : [];
                    matchedIndexes.UnionWith(UserTransferRuleMatcher.FindMatchedIndexes(
                        candidateTransactions,
                        crossBankRules));
                    return matchedIndexes;
                });
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInTransferRule>> GetTransferRulesAsync(CancellationToken ct = default)
        {
            return _transferRuleService.GetAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInSystemTransferRule>> GetSystemTransferRulesAsync(
            CancellationToken ct = default)
        {
            var internalTransferMatchingEnabled = await _userSettingsService
                .IsInternalTransferMatchingEnabledAsync(ct);
            var crossBankTransferMatchingEnabled = await _userSettingsService
                .IsCrossBankTransferMatchingEnabledAsync(ct);

            return await _transferRuleService.GetSystemAsync(
                internalTransferMatchingEnabled,
                crossBankTransferMatchingEnabled,
                ct);
        }

        /// <inheritdoc />
        public Task<ZInTransferRule> CreateTransferRuleAsync(
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default)
        {
            return _transferRuleService.CreateAsync(request, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransferRule> UpdateTransferRuleAsync(
            int ruleId,
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default)
        {
            return _transferRuleService.UpdateAsync(ruleId, request, ct);
        }

        /// <inheritdoc />
        public Task DeleteTransferRuleAsync(int ruleId, CancellationToken ct = default)
        {
            return _transferRuleService.DeleteAsync(ruleId, ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInTransaction>> GetTransactionSplitAsync(
            string provider, int transactionId, CancellationToken ct = default) =>
            GetProvider(provider).GetTransactionSplitAsync(transactionId, ct);

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransaction>> SaveTransactionSplitAsync(
            string provider,
            int transactionId,
            SaveZInTransactionSplitRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var adapter = GetProvider(provider);
            await EnsureCustomProviderCategoriesExistAsync(
                adapter,
                request.Children.Select(child => child.Category),
                ct);
            return await adapter.SaveTransactionSplitAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public async Task<ZInTransaction> UpdateSplitTransactionAsync(
            string provider,
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var adapter = GetProvider(provider);
            await EnsureCustomProviderCategoriesExistAsync(adapter, [request.Category], ct);
            return await adapter.UpdateSplitTransactionAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransaction> RevertTransactionSplitAsync(
            string provider,
            int transactionId,
            CancellationToken ct = default) =>
            GetProvider(provider).RevertTransactionSplitAsync(transactionId, ct);

        /// <inheritdoc />
        public Task<ZInTransaction> UpdateTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionDescriptionOverrideRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateTransactionDescriptionOverrideAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransaction> ClearTransactionDescriptionOverrideAsync(
            string provider,
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default) =>
            GetProvider(provider).ClearTransactionDescriptionOverrideAsync(
                transactionId,
                applyToMatchingTransactions,
                ct);

        /// <inheritdoc />
        public Task<ZInTransaction> UpdateTransactionNameAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionNameRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateTransactionNameAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<CustomTransactionCategory>> GetCustomTransactionCategoriesAsync(
            CancellationToken ct = default)
        {
            return _customTransactionCategoryService.GetCategoriesAsync(ct);
        }

        /// <inheritdoc />
        public Task<CustomTransactionCategory> CreateCustomTransactionCategoryAsync(
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            return _customTransactionCategoryService.CreateCategoryAsync(request, ct);
        }

        /// <inheritdoc />
        public async Task<CustomTransactionCategory> UpdateCustomTransactionCategoryAsync(
            int categoryId,
            SaveCustomTransactionCategoryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var existingCategory = await _customTransactionCategoryService.GetCategoryAsync(categoryId, ct);
            if (request.Icon != null && string.Equals(existingCategory.Name, request.Name?.Trim(), StringComparison.Ordinal))
            {
                return await _customTransactionCategoryService.UpdateCategoryAsync(categoryId, request, ct);
            }

            using var scope = new TransactionScope(
                TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
                TransactionScopeAsyncFlowOption.Enabled);
            foreach (var adapter in _providers.Values)
            {
                var providerCategory = (await adapter.GetCustomProviderCategoriesAsync(ct))
                    .FirstOrDefault(category => string.Equals(
                        category.Name,
                        existingCategory.Name,
                        StringComparison.Ordinal));
                if (providerCategory != null)
                {
                    await adapter.UpdateCustomProviderCategoryAsync(
                        providerCategory.Id,
                        new UpdateZInProviderCategoryRequest(request.Name),
                        ct);
                }
            }

            var category = await _customTransactionCategoryService.UpdateCategoryAsync(
                categoryId,
                request,
                ct);
            scope.Complete();
            return category;
        }

        /// <inheritdoc />
        public async Task DeleteCustomTransactionCategoryAsync(
            int categoryId,
            CancellationToken ct = default)
        {
            var existingCategory = await _customTransactionCategoryService.GetCategoryAsync(categoryId, ct);

            using var scope = new TransactionScope(
                TransactionScopeOption.Required,
                new TransactionOptions { IsolationLevel = IsolationLevel.ReadCommitted },
                TransactionScopeAsyncFlowOption.Enabled);
            foreach (var adapter in _providers.Values)
            {
                var providerCategory = (await adapter.GetCustomProviderCategoriesAsync(ct))
                    .FirstOrDefault(category => string.Equals(
                        category.Name,
                        existingCategory.Name,
                        StringComparison.Ordinal));
                if (providerCategory != null)
                {
                    await adapter.DeleteCustomProviderCategoryAsync(providerCategory.Id, ct);
                }
            }

            await _customTransactionCategoryService.DeleteCategoryAsync(categoryId, ct);
            scope.Complete();
        }

        /// <inheritdoc />
        public async Task<ZInTransaction> UpdateTransactionCategoryOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var adapter = GetProvider(provider);
            await EnsureCustomProviderCategoriesExistAsync(adapter, [request.Category], ct);
            return await adapter.UpdateTransactionCategoryOverrideAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransaction> ClearTransactionCategoryOverrideAsync(
            string provider,
            int transactionId,
            bool applyToMatchingTransactions = false,
            CancellationToken ct = default) =>
            GetProvider(provider).ClearTransactionCategoryOverrideAsync(
                transactionId,
                applyToMatchingTransactions,
                ct);

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInTransactionOverrideHistoryEntry>> GetTransactionOverrideHistoryAsync(
            string provider,
            int transactionId,
            CancellationToken ct = default) =>
            GetProvider(provider).GetTransactionOverrideHistoryAsync(transactionId, ct);

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransactionOverrideRule>> GetTransactionOverrideRulesAsync(
            CancellationToken ct = default)
        {
            var rules = new List<ZInTransactionOverrideRule>();
            foreach (var provider in _providers.Values)
            {
                rules.AddRange(await provider.GetTransactionOverrideRulesAsync(ct));
            }

            return rules
                .OrderByDescending(rule => rule.CreatedAtUtc)
                .ThenBy(rule => rule.Provider)
                .ThenBy(rule => rule.Description)
                .ToList();
        }

        /// <inheritdoc />
        public Task DeleteTransactionOverrideRuleAsync(
            string provider,
            int ruleId,
            CancellationToken ct = default) =>
            GetProvider(provider).DeleteTransactionOverrideRuleAsync(ruleId, ct);

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransactionNameRule>> GetTransactionNameRulesAsync(
            CancellationToken ct = default)
        {
            var rules = new List<ZInTransactionNameRule>();
            foreach (var provider in _providers.Values)
            {
                rules.AddRange(await provider.GetTransactionNameRulesAsync(ct));
            }

            return rules
                .OrderByDescending(rule => rule.CreatedAtUtc)
                .ThenBy(rule => rule.Provider)
                .ThenBy(rule => rule.Name)
                .ToList();
        }

        /// <inheritdoc />
        public Task UpdateTransactionNameRuleAsync(
            string provider,
            int ruleId,
            UpdateZInTransactionNameRuleRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateTransactionNameRuleAsync(ruleId, request, ct);
        }

        /// <inheritdoc />
        public Task DeleteTransactionNameRuleAsync(
            string provider,
            int ruleId,
            CancellationToken ct = default) =>
            GetProvider(provider).DeleteTransactionNameRuleAsync(ruleId, ct);

        private IFinancialProviderAdapter GetProvider(string provider)
        {
            if (string.IsNullOrWhiteSpace(provider) || !_providers.TryGetValue(provider, out var adapter))
            {
                throw new InvalidOperationException("The selected financial provider is not supported.");
            }

            return adapter;
        }

        private async Task EnsureCustomProviderCategoriesExistAsync(
            IFinancialProviderAdapter adapter,
            IEnumerable<string> categoryNames,
            CancellationToken ct)
        {
            foreach (var categoryName in categoryNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (await _customTransactionCategoryService.FindCategoryAsync(categoryName, ct) != null)
                {
                    await adapter.CreateProviderCategoryAsync(
                        new CreateZInProviderCategoryRequest(categoryName),
                        ct);
                }
            }
        }
    }
}
