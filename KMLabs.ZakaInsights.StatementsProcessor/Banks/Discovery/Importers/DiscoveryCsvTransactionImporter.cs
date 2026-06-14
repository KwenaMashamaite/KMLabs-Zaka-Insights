using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Models.Csv;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Importers
{
    internal sealed class DiscoveryCsvTransactionImporter : IStatementImporter
    {
        private readonly IDiscoveryCsvTransactionParser _parser;
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryCsvTransactionImporter(
            IDiscoveryCsvTransactionParser parser,
            DiscoveryBankDbContext db)
        {
            _parser = parser;
            _db = db;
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

                var typeId = await FindOrCreateTransactionTypeIdAsync(t.Type, ct);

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
                return;
            }

            var statementDate = AsUtcDate(parsed.ToDate);
            var statementName = $"{account.Name} transactions";

            if (account.AccountType == DiscoveryAccountType.CreditCard)
            {
                _db.CreditCardStatements.Add(new DiscoveryCreditCardStatement
                {
                    AccountId = account.Id,
                    Name = statementName,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    PaymentDate = statementDate,
                    Transactions = transactions
                });
            }
            else if (account.AccountType == DiscoveryAccountType.SavingsAccount)
            {
                _db.SavingsAccountStatements.Add(new DiscoverySavingsAccountStatement
                {
                    AccountId = account.Id,
                    Name = statementName,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    Transactions = transactions
                });
            }
            else
            {
                _db.TransactionAccountStatements.Add(new DiscoveryTransactionAccountStatement
                {
                    AccountId = account.Id,
                    Name = statementName,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    Transactions = transactions
                });
            }

            await _db.SaveChangesAsync(ct);
        }

        private async Task<int> FindOrCreateTransactionTypeIdAsync(string type, CancellationToken ct)
        {
            var name = type.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new StatementImportValidationException("Transaction type is required.");
            }

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(x => x.Name == name, ct);
            if (existing != null)
            {
                return existing.Id;
            }

            var transactionType = new DiscoveryTransactionType { Name = name };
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
                .SelectMany(x => x.Transactions);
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
