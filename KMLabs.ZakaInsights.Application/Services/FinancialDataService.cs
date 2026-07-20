using System.Transactions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class FinancialDataService : IFinancialDataService
    {
        private readonly IReadOnlyDictionary<string, IFinancialProviderAdapter> _providers;
        private readonly ISavingsService _savingsService;
        private readonly IUserSettingsService _userSettingsService;

        /// <summary>
        /// Creates a new financial data service.
        /// </summary>
        /// <param name="providers">The registered financial provider adapters.</param>
        /// <param name="savingsService">The savings data service.</param>
        /// <param name="userSettingsService">The user settings service.</param>
        public FinancialDataService(
            IEnumerable<IFinancialProviderAdapter> providers,
            ISavingsService savingsService,
            IUserSettingsService userSettingsService)
        {
            _providers = providers.ToDictionary(
                provider => provider.Provider.Key,
                StringComparer.OrdinalIgnoreCase);
            _savingsService = savingsService;
            _userSettingsService = userSettingsService;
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

            var points = dates.Select(date => new ZInCreditUtilizationPoint(
                    date,
                    accountUtilizations.Sum(utilization => utilization.Points
                        .Where(point => point.Date.Date <= date)
                        .OrderBy(point => point.Date)
                        .LastOrDefault()?.UtilizedAmount ?? 0m),
                    combinedCreditLimit,
                    null))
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
        public Task<ZInTransactionQueryResult> QueryTransactionsAsync(
            string provider,
            ZInTransactionFilter filter,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(filter);
            return GetProvider(provider).QueryTransactionsAsync(filter, ct);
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

            return FinancialTransactionQueryProcessor.Process(
                transactions,
                new ZInTransactionFilter(),
                crossBankTransferMatchingEnabled
                    ? CrossBankTransferMatcher.FindMatchedIndexes
                    : null);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInTransaction>> SaveTransactionSplitAsync(
            string provider,
            int transactionId,
            SaveZInTransactionSplitRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).SaveTransactionSplitAsync(transactionId, request, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransaction> UpdateSplitTransactionAsync(
            string provider,
            int transactionId,
            UpdateZInSplitTransactionRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateSplitTransactionAsync(transactionId, request, ct);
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
        public Task<string> CreateProviderCategoryAsync(
            string provider,
            CreateZInProviderCategoryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).CreateProviderCategoryAsync(request, ct);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<ZInProviderCategory>> GetCustomProviderCategoriesAsync(
            string provider,
            CancellationToken ct = default)
        {
            return GetProvider(provider).GetCustomProviderCategoriesAsync(ct);
        }

        /// <inheritdoc />
        public Task<ZInProviderCategory> UpdateCustomProviderCategoryAsync(
            string provider,
            int categoryId,
            UpdateZInProviderCategoryRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateCustomProviderCategoryAsync(categoryId, request, ct);
        }

        /// <inheritdoc />
        public Task DeleteCustomProviderCategoryAsync(
            string provider,
            int categoryId,
            CancellationToken ct = default)
        {
            return GetProvider(provider).DeleteCustomProviderCategoryAsync(categoryId, ct);
        }

        /// <inheritdoc />
        public Task<ZInTransaction> UpdateTransactionCategoryOverrideAsync(
            string provider,
            int transactionId,
            UpdateZInTransactionCategoryOverrideRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return GetProvider(provider).UpdateTransactionCategoryOverrideAsync(transactionId, request, ct);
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

        private IFinancialProviderAdapter GetProvider(string provider)
        {
            if (string.IsNullOrWhiteSpace(provider) || !_providers.TryGetValue(provider, out var adapter))
            {
                throw new InvalidOperationException("The selected financial provider is not supported.");
            }

            return adapter;
        }
    }
}
