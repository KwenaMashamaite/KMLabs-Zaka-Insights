using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Csv;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers
{
    internal sealed class DiscoveryCsvTransactionImporter : IStatementImporter
    {
        private readonly IDiscoveryCsvTransactionParser _parser;
        private readonly DiscoveryBankDbContext _db;
        private readonly IIntegrationEventPublisher _eventPublisher;

        public DiscoveryCsvTransactionImporter(
            IDiscoveryCsvTransactionParser parser,
            DiscoveryBankDbContext db,
            IIntegrationEventPublisher eventPublisher)
        {
            _parser = parser;
            _db = db;
            _eventPublisher = eventPublisher;
        }

        public StatementProvider Provider => StatementProvider.Discovery;

        public Enum ImportType => DiscoveryStatementImportType.Csv;

        public async Task ImportAsync(
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(options?.FileName))
            {
                throw new StatementImportValidationException("The uploaded CSV does not match the expected official Discovery transactions format.");
            }

            var parsed = await _parser.ParseAsync(stream, options.FileName, ct);
            var account = await _db.Accounts
                .FirstOrDefaultAsync(x =>
                    x.UserId == userId &&
                    x.AccountNumber == parsed.AccountNumber,
                    ct);

            if (account == null)
            {
                throw new StatementImportValidationException(
                    $"Discovery account {parsed.AccountNumber} was not found. Import the account statement before uploading transactions.");
            }

            var periodFrom = AsUtcDate(parsed.FromDate);
            var periodTo = AsUtcDate(parsed.ToDate);
            var importedStatementPeriods = await GetImportedStatementPeriodsAsync(
                account.Id,
                periodFrom,
                periodTo,
                ct);
            var existingTransactionCounts = await GetExistingTransactionCountsAsync(
                account.Id,
                periodFrom,
                periodTo,
                ct);
            var transactions = new List<DiscoveryTransaction>();

            foreach (var t in parsed.Transactions)
            {
                if (IsInImportedStatementPeriod(t.Date, importedStatementPeriods))
                {
                    continue;
                }

                var transactionKey = CreateTransactionKey(t);

                if (existingTransactionCounts.TryGetValue(transactionKey, out var existingCount) && existingCount > 0)
                {
                    existingTransactionCounts[transactionKey] = existingCount - 1;
                    continue;
                }

                var typeId = await FindOrCreateTransactionTypeIdAsync(userId, t.Type, ct);

                transactions.Add(new DiscoveryTransaction
                {
                    Date = AsUtcDate(t.Date),
                    Type = t.Type,
                    Details = t.Details,
                    ImportSource = DiscoveryTransactionImportSource.transactionsFile,
                    Amount = t.Amount,
                    IsCredit = t.IsCredit,
                    TransactionTypeId = typeId
                });
            }

            if (transactions.Count == 0)
            {
                await PublishCreditCardTransactionsImportedAsync(
                    account,
                    userId,
                    periodTo,
                    transactions,
                    ct);
                return;
            }

            var statementId = await _db.Statements
                .Where(item => item.AccountId == account.Id)
                .OrderByDescending(item => item.PeriodTo)
                .ThenByDescending(item => item.Id)
                .Select(item => item.Id)
                .FirstOrDefaultAsync(ct);

            if (statementId == 0)
            {
                throw new StatementImportValidationException(
                    $"Discovery account {parsed.AccountNumber} does not have a statement. Import the account statement before uploading transactions.");
            }

            foreach (var transaction in transactions)
            {
                transaction.StatementId = statementId;
            }

            _db.Transactions.AddRange(transactions);

            await _db.SaveChangesAsync(ct);

            await PublishCreditCardTransactionsImportedAsync(
                account,
                userId,
                periodTo,
                transactions,
                ct);
        }

        private async Task PublishCreditCardTransactionsImportedAsync(
            DiscoveryAccount account,
            string userId,
            DateTime dataThrough,
            IReadOnlyCollection<DiscoveryTransaction> transactions,
            CancellationToken ct)
        {
            if (account.AccountType != DiscoveryAccountType.CreditCard)
            {
                return;
            }

            var debitAmount = transactions
                .Where(transaction => !transaction.IsCredit)
                .Sum(transaction => transaction.Amount);
            var creditAmount = transactions
                .Where(transaction => transaction.IsCredit)
                .Sum(transaction => transaction.Amount);

            await _eventPublisher.PublishAsync(
                new CreditCardTransactionsImportedEvent(
                    userId,
                    FinancialProviders.DiscoveryKey,
                    account.AccountNumber,
                    dataThrough,
                    debitAmount,
                    creditAmount),
                ct);
        }

        private async Task<int?> FindOrCreateTransactionTypeIdAsync(
            string userId,
            string type,
            CancellationToken ct)
        {
            var name = type.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(
                x => x.UserId == userId && x.Name == name,
                ct);
            if (existing != null)
            {
                return existing.Id;
            }

            var transactionType = new DiscoveryTransactionType
            {
                Name = name,
                UserId = userId
            };
            _db.TransactionTypes.Add(transactionType);
            await _db.SaveChangesAsync(ct);

            return transactionType.Id;
        }

        private async Task<Dictionary<DiscoveryTransactionImportKey, int>> GetExistingTransactionCountsAsync(
            int accountId,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken ct)
        {
            var existing = await GetAccountTransactions(accountId)
                .Where(x => x.Date >= periodFrom && x.Date <= periodTo)
                .Select(x => new
                {
                    x.Date,
                    x.Type,
                    x.Details,
                    x.Amount,
                    x.IsCredit
                })
                .ToListAsync(ct);

            return existing
                .GroupBy(x => DiscoveryTransactionDuplicateKey.Create(
                    x.Date,
                    x.Type,
                    x.Details,
                    x.Amount,
                    x.IsCredit))
                .ToDictionary(group => group.Key, group => group.Count());
        }

        private async Task<IReadOnlyList<StatementPeriod>> GetImportedStatementPeriodsAsync(
            int accountId,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken ct)
        {
            return await _db.Statements
                .AsNoTracking()
                .Where(x =>
                    x.AccountId == accountId &&
                    x.PeriodFrom <= periodTo &&
                    x.PeriodTo >= periodFrom &&
                    x.Transactions.Any(transaction => transaction.ImportSource == DiscoveryTransactionImportSource.statementFile))
                .Select(x => new StatementPeriod(x.PeriodFrom, x.PeriodTo))
                .ToListAsync(ct);
        }

        private static bool IsInImportedStatementPeriod(
            DateTime transactionDate,
            IReadOnlyCollection<StatementPeriod> importedStatementPeriods)
        {
            var date = AsUtcDate(transactionDate);

            return importedStatementPeriods.Any(period =>
                date >= period.From &&
                date <= period.To);
        }

        private IQueryable<DiscoveryTransaction> GetAccountTransactions(int accountId)
        {
            return _db.Statements
                .Where(x => x.AccountId == accountId)
                .SelectMany(x => x.Transactions)
                .Where(x => !x.ParentTransactionId.HasValue);
        }

        private static DiscoveryTransactionImportKey CreateTransactionKey(DiscoveryCsvTransaction transaction)
        {
            return DiscoveryTransactionDuplicateKey.Create(transaction);
        }

        private static DateTime AsUtcDate(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        }

        private sealed record StatementPeriod(DateTime From, DateTime To);
    }
}
