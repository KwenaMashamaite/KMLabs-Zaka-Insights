using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using DiscoveryTransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransaction;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public class DiscoveryBankService : IDiscoveryBankService
    {
        private readonly IStatementImportService _statementImportService;
        private readonly DiscoveryBankDbContext _db;
        private readonly ILogger<DiscoveryBankService> _logger;

        public DiscoveryBankService(
            IStatementImportService statementImportService,
            DiscoveryBankDbContext db,
            ILogger<DiscoveryBankService> logger)
        {
            _statementImportService = statementImportService;
            _db = db;
            _logger = logger;
        }

        /// <inheritdoc />
        public Task ImportStatementAsync(Stream stream, CancellationToken ct = default)
        {
            _logger.LogDebug("Importing Discovery PDF statement.");

            return _statementImportService.ImportAsync(
                StatementProvider.Discovery,
                DiscoveryStatementImportType.Pdf,
                stream,
                ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<BankAccountInfo>> GetAccountsAsync(CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank accounts.");

            return await _db.Accounts
                .AsNoTracking()
                .OrderBy(account => account.AccountType)
                .ThenBy(account => account.AccountNumber)
                .Select(account => new BankAccountInfo(
                    account.AccountNumber,
                    account.AccountType.ToString()))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<DiscoveryBankTransaction>> GetTransactionsAsync(
            DiscoveryBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transactions.");

            filter ??= new DiscoveryBankTransactionFilter();

            if (HasValue(filter.AccountType) &&
                !TryParseAccountType(filter.AccountType, out _))
            {
                return Array.Empty<DiscoveryBankTransaction>();
            }

            var query = BuildQuery(filter);
            query = ApplySort(query, filter.Sort ?? new DiscoveryBankTransactionSort());

            return await query
                .Select(transaction => new DiscoveryBankTransaction(
                    transaction.Date,
                    transaction.Type,
                    transaction.CardNumberMasked,
                    transaction.Details,
                    transaction.Amount,
                    transaction.IsCredit))
                .ToListAsync(ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<TransactionSummary>> GetTransactionSummariesAsync(
            DiscoveryBankTransactionFilter filter,
            CancellationToken ct = default)
        {
            _logger.LogDebug("Getting Discovery Bank transaction summaries.");

            filter ??= new DiscoveryBankTransactionFilter();

            if (HasValue(filter.AccountType) &&
                !TryParseAccountType(filter.AccountType, out _))
            {
                return Array.Empty<TransactionSummary>();
            }

            var summaryTransactions = await BuildQuery(filter)
                .Select(transaction => new DiscoverySummaryTransaction(
                    transaction.Type,
                    transaction.Amount,
                    transaction.IsCredit))
                .ToListAsync(ct);

            var moneyIn = BuildSummary(
                summaryTransactions,
                "Money in",
                isCredit: true);

            var moneyOut = BuildSummary(
                summaryTransactions,
                "Money out",
                isCredit: false);

            var summaries = new List<TransactionSummary>();
            AddIfNotEmpty(summaries, moneyIn);
            AddIfNotEmpty(summaries, moneyOut);

            if (summaries.Count > 0)
            {
                summaries.Add(new TransactionSummary(
                    "Net movement",
                    moneyIn.Total - moneyOut.Total,
                    new[]
                    {
                        new TransactionSummaryItem("Money in", moneyIn.Total),
                        new TransactionSummaryItem("Money out", moneyOut.Total)
                    }));
            }

            return summaries;
        }

        private IQueryable<DiscoveryTransactionEntity> BuildQuery(DiscoveryBankTransactionFilter filter)
        {
            var query = _db.Transactions.AsNoTracking();

            if (HasValue(filter.AccountType) &&
                TryParseAccountType(filter.AccountType, out var parsedAccountType))
            {
                query = query.Where(transaction => transaction.Statement.Account.AccountType == parsedAccountType);
            }

            if (HasValue(filter.AccountNumber))
            {
                var accountNumber = filter.AccountNumber.Trim();
                query = query.Where(transaction => transaction.Statement.Account.AccountNumber == accountNumber);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = AsUtcDate(filter.FromDate.Value);
                query = query.Where(transaction => transaction.Date >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDateExclusive = AsUtcDate(filter.ToDate.Value).AddDays(1);
                query = query.Where(transaction => transaction.Date < toDateExclusive);
            }

            if (HasValue(filter.Type))
            {
                var type = filter.Type.Trim();
                query = query.Where(transaction => transaction.Type == type);
            }

            if (HasValue(filter.CardNumberMasked))
            {
                var cardNumberMasked = filter.CardNumberMasked.Trim();
                query = query.Where(transaction => transaction.CardNumberMasked == cardNumberMasked);
            }

            if (HasValue(filter.Details))
            {
                var details = filter.Details.Trim();
                query = query.Where(transaction => transaction.Details.Contains(details));
            }

            if (filter.MinimumAmount.HasValue)
            {
                query = query.Where(transaction => transaction.Amount >= filter.MinimumAmount.Value);
            }

            if (filter.MaximumAmount.HasValue)
            {
                query = query.Where(transaction => transaction.Amount <= filter.MaximumAmount.Value);
            }

            if (filter.IsCredit.HasValue)
            {
                query = query.Where(transaction => transaction.IsCredit == filter.IsCredit.Value);
            }

            return query;
        }

        private static IOrderedQueryable<DiscoveryTransactionEntity> ApplySort(
            IQueryable<DiscoveryTransactionEntity> query,
            DiscoveryBankTransactionSort sort)
        {
            var ordered = sort.SortBy switch
            {
                DiscoveryBankTransactionSortBy.Type => Sort(query, sort.Direction, transaction => transaction.Type),
                DiscoveryBankTransactionSortBy.CardNumberMasked => Sort(query, sort.Direction, transaction => transaction.CardNumberMasked),
                DiscoveryBankTransactionSortBy.Details => Sort(query, sort.Direction, transaction => transaction.Details),
                DiscoveryBankTransactionSortBy.Amount => Sort(query, sort.Direction, transaction => transaction.Amount),
                DiscoveryBankTransactionSortBy.IsCredit => Sort(query, sort.Direction, transaction => transaction.IsCredit),
                _ => Sort(query, sort.Direction, transaction => transaction.Date)
            };

            return ordered.ThenBy(transaction => transaction.Id);
        }

        private static IOrderedQueryable<DiscoveryTransactionEntity> Sort<TKey>(
            IQueryable<DiscoveryTransactionEntity> query,
            TransactionSortDirection direction,
            System.Linq.Expressions.Expression<Func<DiscoveryTransactionEntity, TKey>> keySelector)
        {
            return direction == TransactionSortDirection.Descending
                ? query.OrderByDescending(keySelector)
                : query.OrderBy(keySelector);
        }

        private static TransactionSummary BuildSummary(
            IReadOnlyList<DiscoverySummaryTransaction> transactions,
            string name,
            bool isCredit)
        {
            var items = transactions
                .Where(transaction => transaction.IsCredit == isCredit)
                .GroupBy(transaction => transaction.Type)
                .Select(group => new TransactionSummaryItem(
                    group.Key,
                    group.Sum(transaction => transaction.Amount)))
                .OrderByDescending(item => item.Amount)
                .ToList();

            return new TransactionSummary(name, items.Sum(item => item.Amount), items);
        }

        private static void AddIfNotEmpty(List<TransactionSummary> summaries, TransactionSummary summary)
        {
            if (summary.Items.Count > 0)
            {
                summaries.Add(summary);
            }
        }

        private static bool HasValue(string? value)
        {
            return !string.IsNullOrWhiteSpace(value);
        }

        private static DateTime AsUtcDate(DateTime value)
        {
            return DateTime.SpecifyKind(value.Date, DateTimeKind.Utc);
        }

        private static bool TryParseAccountType(string accountType, out DiscoveryAccountType parsedAccountType)
        {
            var normalized = accountType
                .Trim()
                .Replace(" ", string.Empty)
                .Replace("-", string.Empty)
                .Replace("_", string.Empty);

            return Enum.TryParse(normalized, ignoreCase: true, out parsedAccountType);
        }

        private sealed record DiscoverySummaryTransaction(
            string Type,
            decimal Amount,
            bool IsCredit);
    }
}
