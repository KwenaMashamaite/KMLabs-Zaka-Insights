using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Providers;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Transfers.Context;
using KMLabs.ZakaInsights.DataAccess.Transfers.Entities;
using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.DTOs.Financial;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class TransferRuleService : ITransferRuleService
    {
        /// <inheritdoc />
        public Task<T> InWriteTransactionAsync<T>(Func<CancellationToken, Task<T>> write, Func<T, bool> isApplied, CancellationToken ct) =>
            KMLabs.ZakaInsights.Application.Services.ApplicationWriteTransaction.RunAsync(_transfersDb, write, isApplied, ct);

        private readonly TransfersDbContext _transfersDb;
        private readonly ICurrentUserContext _currentUser;
        private readonly IMapper _mapper;
        private readonly IReadOnlyDictionary<string, IFinancialProviderAdapter> _providers;

        /// <summary>Creates a transfer rule service.</summary>
        /// <param name="transfersDb">The data context used to persist transfer rules.</param>
        /// <param name="currentUser">The signed-in user context.</param>
        /// <param name="mapper">The application model mapper.</param>
        /// <param name="providers">The registered financial provider adapters.</param>
        public TransferRuleService(
            TransfersDbContext transfersDb,
            ICurrentUserContext currentUser,
            IMapper mapper,
            IEnumerable<IFinancialProviderAdapter> providers)
        {
            _transfersDb = transfersDb;
            _currentUser = currentUser;
            _mapper = mapper;
            _providers = providers.ToDictionary(
                provider => provider.Provider.Key,
                StringComparer.OrdinalIgnoreCase);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInTransferRule>> GetAsync(CancellationToken ct = default)
        {
            var rules = await _transfersDb.TransferRules
                .AsNoTracking()
                .Where(rule => rule.UserId == _currentUser.UserId)
                .OrderByDescending(rule => rule.UpdatedAtUtc)
                .ThenBy(rule => rule.Name)
                .ToListAsync(ct);

            return _mapper.Map<IReadOnlyList<ZInTransferRule>>(rules);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<ZInSystemTransferRule>> GetSystemAsync(
            bool internalTransferMatchingEnabled,
            bool crossBankTransferMatchingEnabled,
            CancellationToken ct = default)
        {
            var entities = await _transfersDb.SystemTransferRules
                .AsNoTracking()
                .OrderBy(rule => rule.Id)
                .ToListAsync(ct);
            var rules = _mapper.Map<IReadOnlyList<ZInSystemTransferRule>>(entities);

            return rules
                .Select(rule => rule with
                {
                    IsEnabled = rule.Type == TransferRuleType.InterAccount
                        ? internalTransferMatchingEnabled
                        : crossBankTransferMatchingEnabled
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<ZInTransferRule> CreateAsync(
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateRequest(request);

            var selectedTransactions = await GetSelectedTransactionsAsync(request, ct);
            var now = DateTime.UtcNow;
            var rule = new TransferRule
            {
                UserId = _currentUser.UserId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            ApplyRequest(rule, request, selectedTransactions.Source, selectedTransactions.Destination);

            _transfersDb.TransferRules.Add(rule);
            await _transfersDb.SaveChangesAsync(ct);

            return _mapper.Map<ZInTransferRule>(rule);
        }

        /// <inheritdoc />
        public async Task<ZInTransferRule> UpdateAsync(
            int ruleId,
            SaveZInTransferRuleRequest request,
            CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ValidateRequest(request);

            var rule = await _transfersDb.TransferRules
                .FirstOrDefaultAsync(
                    item => item.Id == ruleId && item.UserId == _currentUser.UserId,
                    ct) ?? throw new KeyNotFoundException("The selected transfer rule was not found.");
            var selectedTransactions = await GetSelectedTransactionsAsync(request, ct);

            ApplyRequest(rule, request, selectedTransactions.Source, selectedTransactions.Destination);
            rule.UpdatedAtUtc = DateTime.UtcNow;
            await _transfersDb.SaveChangesAsync(ct);

            return _mapper.Map<ZInTransferRule>(rule);
        }

        /// <inheritdoc />
        public async Task DeleteAsync(int ruleId, CancellationToken ct = default)
        {
            var rule = await _transfersDb.TransferRules
                .FirstOrDefaultAsync(
                    item => item.Id == ruleId && item.UserId == _currentUser.UserId,
                    ct) ?? throw new KeyNotFoundException("The selected transfer rule was not found.");

            _transfersDb.TransferRules.Remove(rule);
            await _transfersDb.SaveChangesAsync(ct);
        }

        private static void ValidateRequest(SaveZInTransferRuleRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                throw new InvalidOperationException("A transfer rule name is required.");
            }

            if (request.Name.Trim().Length > 120)
            {
                throw new InvalidOperationException("The transfer rule name cannot exceed 120 characters.");
            }

            if (string.IsNullOrWhiteSpace(request.SourceProvider) ||
                string.IsNullOrWhiteSpace(request.DestinationProvider) ||
                string.IsNullOrWhiteSpace(request.SourceAccountNumber) ||
                string.IsNullOrWhiteSpace(request.DestinationAccountNumber))
            {
                throw new InvalidOperationException("Select a source and destination account.");
            }

            if (request.SourceTransactionId <= 0 || request.DestinationTransactionId <= 0)
            {
                throw new InvalidOperationException("Select a source and destination transaction.");
            }

            if (!Enum.IsDefined(request.Type))
            {
                throw new InvalidOperationException("Select a valid transfer type.");
            }

            if (!request.ApplyToExistingTransactions && !request.ApplyToFutureTransactions)
            {
                throw new InvalidOperationException("Select existing transactions, future transactions, or both.");
            }

            var sameProvider = string.Equals(
                request.SourceProvider,
                request.DestinationProvider,
                StringComparison.OrdinalIgnoreCase);
            if (request.Type == TransferRuleType.InterAccount && !sameProvider)
            {
                throw new InvalidOperationException("Inter-account rules must use accounts from the same bank.");
            }

            if (request.Type == TransferRuleType.CrossBank && sameProvider)
            {
                throw new InvalidOperationException("Cross-bank rules must use accounts from different banks.");
            }

            if (sameProvider && string.Equals(
                    request.SourceAccountNumber,
                    request.DestinationAccountNumber,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Select different source and destination accounts.");
            }
        }

        private async Task<(ZInTransaction Source, ZInTransaction Destination)> GetSelectedTransactionsAsync(
            SaveZInTransferRuleRequest request,
            CancellationToken ct)
        {
            var source = await GetSelectedTransactionAsync(
                request.SourceProvider,
                request.SourceAccountNumber,
                request.SourceTransactionId,
                ZInTransactionFlow.MoneyOut,
                ct);
            var destination = await GetSelectedTransactionAsync(
                request.DestinationProvider,
                request.DestinationAccountNumber,
                request.DestinationTransactionId,
                ZInTransactionFlow.MoneyIn,
                ct);

            return (source, destination);
        }

        private async Task<ZInTransaction> GetSelectedTransactionAsync(
            string provider,
            string accountNumber,
            int transactionId,
            ZInTransactionFlow flow,
            CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(provider) || !_providers.TryGetValue(provider.Trim(), out var adapter))
            {
                throw new InvalidOperationException("The selected financial provider is not supported.");
            }

            var result = await adapter.QueryTransactionsAsync(
                new ZInTransactionFilter
                {
                    AccountNumbers = [accountNumber.Trim()],
                    Flow = flow
                },
                ct);
            return result.Transactions.FirstOrDefault(transaction =>
                    transaction.Id == transactionId &&
                    string.Equals(
                        transaction.AccountNumber,
                        accountNumber,
                        StringComparison.OrdinalIgnoreCase))
                ?? throw new KeyNotFoundException("The selected transaction was not found for the selected account.");
        }

        private static void ApplyRequest(
            TransferRule rule,
            SaveZInTransferRuleRequest request,
            ZInTransaction source,
            ZInTransaction destination)
        {
            rule.Name = request.Name.Trim();
            rule.Type = request.Type;
            rule.SourceProvider = request.SourceProvider.Trim();
            rule.SourceAccountNumber = request.SourceAccountNumber.Trim();
            rule.SourceDescription = source.Description.Trim();
            rule.SourceCategory = source.Category.Trim();
            rule.DestinationProvider = request.DestinationProvider.Trim();
            rule.DestinationAccountNumber = request.DestinationAccountNumber.Trim();
            rule.DestinationDescription = destination.Description.Trim();
            rule.DestinationCategory = destination.Category.Trim();
            rule.ApplyToExistingTransactions = request.ApplyToExistingTransactions;
            rule.ApplyToFutureTransactions = request.ApplyToFutureTransactions;
        }
    }
}
