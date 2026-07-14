using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using Microsoft.EntityFrameworkCore;
using CapitecStatement = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf.Statement;
using StatementEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Statement;
using TransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Transaction;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Persistance
{
    public class CapitecStatementHandler : ICapitecStatementHandler
    {
        private readonly CapitecBankDbContext _db;

        public CapitecStatementHandler(CapitecBankDbContext db)
        {
            _db = db;
        }

        public async Task HandleAsync(
            CapitecStatement data,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default)
        {
            var accountType = await _db.AccountTypes
                .FirstOrDefaultAsync(x => x.Name == data.AccountType, ct);

            if (accountType == null)
            {
                accountType = new AccountType
                {
                    Name = data.AccountType
                };

                _db.AccountTypes.Add(accountType);
                await _db.SaveChangesAsync(ct);
            }

            var account = await _db.Accounts
                .FirstOrDefaultAsync(x => x.UserId == userId && x.AccountNumber == data.AccountNumber, ct);

            if (account == null)
            {
                account = new Account
                {
                    AccountNumber = data.AccountNumber,
                    Name = CleanAccountName(data.AccountName, data.AccountType),
                    UserId = userId,
                    IsSavingsAccount = options?.IsSavingsAccount ?? false,
                    SavingsName = CleanSavingsName(options?.SavingsName),
                    AccountTypeId = accountType.Id
                };

                _db.Accounts.Add(account);
                await _db.SaveChangesAsync(ct);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(account.Name))
                {
                    account.Name = CleanAccountName(data.AccountName, data.AccountType);
                }
                ApplySavingsOptions(account, options);
                await _db.SaveChangesAsync(ct);
            }

            var fromDate = AsUtc(data.FromDate);
            var toDate = AsUtc(data.ToDate);
            var printDate = AsUtc(data.PrintDate);

            var existingTransactionCounts = await GetExistingTransactionCountsAsync(account.Id, fromDate, toDate, ct);

            var statement = new StatementEntity
            {
                AccountId = account.Id,
                FromDate = fromDate,
                ToDate = toDate,
                PrintDate = printDate,
                CreatedAtUtc = DateTime.UtcNow,
                OpeningBalance = data.OpeningBalance,
                ClosingBalance = data.ClosingBalance,
                AvailableBalance = data.AvailableBalance
            };

            var classifications = await _db.Classifications
                .Where(c => c.UserId == userId)
                .ToDictionaryAsync(c => c.Name, ct);

            foreach (var tx in data.Transactions)
            {
                var transactionKey = CreateTransactionKey(tx);

                if (existingTransactionCounts.TryGetValue(transactionKey, out var existingCount) && existingCount > 0)
                {
                    existingTransactionCounts[transactionKey] = existingCount - 1;
                    continue;
                }

                if (!classifications.TryGetValue(tx.Classification, out var classification))
                {
                    classification = new Classification
                    {
                        Name = tx.Classification,
                        UserId = userId
                    };

                    _db.Classifications.Add(classification);
                    await _db.SaveChangesAsync(ct);

                    classifications[tx.Classification] = classification;
                }

                statement.Transactions.Add(new TransactionEntity
                {
                    Statement = statement,
                    Date = AsUtc(tx.Date),
                    Description = tx.Description,
                    MoneyIn = tx.MoneyIn,
                    MoneyOut = tx.MoneyOut,
                    Fee = tx.Fee,
                    Balance = tx.Balance,
                    ClassificationId = classification.Id
                });
            }

            if (!statement.Transactions.Any())
            {
                return;
            }

            _db.Statements.Add(statement);

            await _db.SaveChangesAsync(ct);
        }

        private async Task<Dictionary<TransactionImportKey, int>> GetExistingTransactionCountsAsync(
            int accountId,
            DateTime fromDate,
            DateTime toDate,
            CancellationToken ct)
        {
            var existing = await _db.Transactions
                .Where(x =>
                    x.Statement.AccountId == accountId &&
                    x.Date >= fromDate &&
                    x.Date <= toDate)
                .Select(x => new
                {
                    x.Date,
                    x.Description,
                    Classification = x.Classification.Name,
                    x.MoneyIn,
                    x.MoneyOut,
                    x.Fee,
                    x.Balance
                })
                .ToListAsync(ct);

            return existing
                .GroupBy(x => new TransactionImportKey(
                    x.Date.Date,
                    Normalize(x.Description),
                    Normalize(x.Classification),
                    x.MoneyIn,
                    x.MoneyOut,
                    x.Fee,
                    x.Balance))
                .ToDictionary(group => group.Key, group => group.Count());
        }

        private static TransactionImportKey CreateTransactionKey(
            KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf.Transaction transaction)
        {
            return new TransactionImportKey(
                AsUtc(transaction.Date).Date,
                Normalize(transaction.Description),
                Normalize(transaction.Classification),
                transaction.MoneyIn,
                transaction.MoneyOut,
                transaction.Fee,
                transaction.Balance);
        }

        private static DateTime AsUtc(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        private static string Normalize(string value)
        {
            return value.Trim().ToUpperInvariant();
        }

        private static void ApplySavingsOptions(Account account, StatementImportOptions? options)
        {
            if (options == null)
            {
                return;
            }

            account.IsSavingsAccount = options.IsSavingsAccount;
            account.SavingsName = CleanSavingsName(options.SavingsName);
        }

        private static string? CleanSavingsName(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string CleanAccountName(string? value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback.Trim() : value.Trim();
        }

        private readonly record struct TransactionImportKey(
            DateTime Date,
            string Description,
            string Classification,
            decimal? MoneyIn,
            decimal? MoneyOut,
            decimal? Fee,
            decimal Balance);
    }
}
