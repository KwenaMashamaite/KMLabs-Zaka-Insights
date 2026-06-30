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

        public FinancialDataService(IEnumerable<IFinancialProviderAdapter> providers, ISavingsService savingsService)
        {
            _providers = providers.ToDictionary(
                provider => provider.Provider.Key,
                StringComparer.OrdinalIgnoreCase);
            _savingsService = savingsService;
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
            CancellationToken ct = default) =>
            GetProvider(provider).ClearTransactionDescriptionOverrideAsync(transactionId, ct);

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
