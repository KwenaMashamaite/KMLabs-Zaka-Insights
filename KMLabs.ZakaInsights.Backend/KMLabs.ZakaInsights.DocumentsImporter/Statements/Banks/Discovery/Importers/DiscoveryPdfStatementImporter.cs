using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Interfaces;
using KMLabs.ZakaInsights.Contracts.Events;
using KMLabs.ZakaInsights.Domain.Providers;
using Microsoft.EntityFrameworkCore;
using PdfTransaction = KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models.Transaction;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Importers
{
    internal class DiscoveryPdfStatementImporter : IStatementImporter
    {
        private readonly IDiscoveryPdfReader _reader;
        private readonly IDiscoveryPdfParser _parser;
        private readonly DiscoveryBankDbContext _db;
        private readonly IIntegrationEventPublisher _eventPublisher;

        public DiscoveryPdfStatementImporter(
            IDiscoveryPdfReader reader,
            IDiscoveryPdfParser parser,
            DiscoveryBankDbContext db,
            IIntegrationEventPublisher eventPublisher)
        {
            _reader = reader;
            _parser = parser;
            _db = db;
            _eventPublisher = eventPublisher;
        }

        public StatementProvider Provider => StatementProvider.Discovery;

        public Enum ImportType => DiscoveryStatementImportType.Pdf;

        public async Task ImportAsync(
            Stream stream,
            string userId,
            StatementImportOptions? options = null,
            CancellationToken ct = default)
        {
            EnsureDiscoveryStatement(stream);
            ResetStream(stream);

            var extract = _reader.Read(stream);
            var parsed = _parser.Parse(extract);
            var accountType = ResolveAccountType(parsed.IsCredit, parsed.IsSavingsAccount);

            var account = await _db.Accounts
                .FirstOrDefaultAsync(x => x.UserId == userId && x.AccountNumber == parsed.AccountNumber, ct);

            if (account == null)
            {
                account = new DiscoveryAccount
                {
                    AccountNumber = parsed.AccountNumber,
                    Name = CleanAccountName(parsed.Name, parsed.AccountNumber),
                    UserId = userId,
                    AccountType = accountType
                };

                _db.Accounts.Add(account);
                await _db.SaveChangesAsync(ct);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(account.Name))
                {
                    account.Name = CleanAccountName(parsed.Name, parsed.AccountNumber);
                }
                account.AccountType = accountType;
                await _db.SaveChangesAsync(ct);
            }

            var statementDate = AsUtcDate(parsed.StatementDate);
            var periodFrom = AsUtcDate(parsed.PeriodFrom);
            var periodTo = AsUtcDate(parsed.PeriodTo);
            var (transactionDateFrom, transactionDateTo) = GetTransactionDateBounds(
                parsed.Transactions,
                periodFrom,
                periodTo);

            await ReplaceTransactionFileTransactionsAsync(
                account.Id,
                parsed.Transactions,
                periodFrom,
                periodTo,
                ct);

            var existingTransactionCounts = await GetExistingTransactionCountsAsync(
                account.Id,
                transactionDateFrom,
                transactionDateTo,
                ct);

            var transactions = new List<DiscoveryTransaction>();

            foreach (var t in parsed.Transactions)
            {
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
                    CardNumberMasked = t.CardNumberMasked,
                    Details = t.Details,
                    ImportSource = DiscoveryTransactionImportSource.statementFile,
                    Amount = t.Amount,
                    IsCredit = t.IsCredit,
                    TransactionTypeId = typeId
                });
            }

            if (transactions.Count == 0)
            {
                return;
            }

            if (accountType == DiscoveryAccountType.CreditCard)
            {
                _db.CreditCardStatements.Add(new DiscoveryCreditCardStatement
                {
                    AccountId = account.Id,
                    Name = parsed.Name,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    CreatedAtUtc = DateTime.UtcNow,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    CreditLimit = parsed.CreditLimit,
                    MinimumAmountDue = parsed.MinimumDue,
                    FullPaymentDue = parsed.FullPaymentDue,
                    PaymentDate = AsUtcDate(parsed.PaymentDate),
                    Transactions = transactions
                });
            }
            else if (accountType == DiscoveryAccountType.SavingsAccount)
            {
                _db.SavingsAccountStatements.Add(new DiscoverySavingsAccountStatement
                {
                    AccountId = account.Id,
                    Name = parsed.Name,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    CreatedAtUtc = DateTime.UtcNow,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    NoticePeriodDays = parsed.NoticePeriodDays,
                    CreditInterestRatePercent = parsed.CreditInterestRatePercent,
                    Transactions = transactions
                });
            }
            else
            {
                _db.TransactionAccountStatements.Add(new DiscoveryTransactionAccountStatement
                {
                    AccountId = account.Id,
                    Name = parsed.Name,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    CreatedAtUtc = DateTime.UtcNow,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    Transactions = transactions
                });
            }

            await _db.SaveChangesAsync(ct);

            if (accountType == DiscoveryAccountType.CreditCard)
            {
                await _eventPublisher.PublishAsync(
                    new CreditCardStatementImportedEvent(
                        userId,
                        FinancialProviders.DiscoveryKey,
                        account.AccountNumber,
                        account.Name,
                        periodTo,
                        parsed.ClosingBalance,
                        parsed.CreditLimit,
                        null),
                    ct);
            }
        }

        private void EnsureDiscoveryStatement(Stream stream)
        {
            try
            {
                var lines = _reader.Read(stream).Lines;
                var text = string.Join(" ", lines);

                var isStandardDiscoveryStatement =
                    lines.Any(line =>
                        line.StartsWith("Discovery", StringComparison.OrdinalIgnoreCase)
                        && line.EndsWith("statement", StringComparison.OrdinalIgnoreCase))
                    && ContainsAll(
                        text,
                        "TAX INVOICE",
                        "Statement number",
                        "Statement date",
                        "Statement period",
                        "Your account summary",
                        "Transaction timeline",
                        "Discovery Bank Limited");

                var isSavingsDiscoveryStatement =
                    lines.Any(line =>
                        line.StartsWith("Discovery", StringComparison.OrdinalIgnoreCase)
                        && line.EndsWith("statement", StringComparison.OrdinalIgnoreCase))
                    && ContainsAll(
                        text,
                        "Statement number",
                        "Statement date",
                        "Statement period",
                        "Discovery Bank Limited")
                    && ContainsAny(text, "Savings", "Your savings")
                    && ContainsAny(text, "Transaction history", "Transactions");

                var isDiscoveryStatement = isStandardDiscoveryStatement || isSavingsDiscoveryStatement;

                if (!isDiscoveryStatement)
                {
                    throw new StatementImportValidationException("The uploaded PDF does not match the expected official Discovery statement format.");
                }
            }
            catch (StatementImportValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new StatementImportValidationException($"The uploaded file could not be read as a valid Discovery PDF statement. {ex.Message}");
            }
        }

        public async Task<int?> FindOrCreateTransactionTypeIdAsync(
            string userId,
            string type,
            CancellationToken ct = default)
        {
            var name = type.Trim();
            if (string.IsNullOrWhiteSpace(name))
                return null;

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(
                x => x.UserId == userId && x.Name == name,
                ct);
            if (existing != null) return existing.Id;

            var transactionType = new DiscoveryTransactionType
            {
                Name = name,
                UserId = userId
            };
            _db.TransactionTypes.Add(transactionType);
            await _db.SaveChangesAsync(ct);

            return transactionType.Id;
        }

        private static DiscoveryAccountType ResolveAccountType(bool isCredit, bool isSavingsAccount)
        {
            if (isCredit)
            {
                return DiscoveryAccountType.CreditCard;
            }

            return isSavingsAccount
                ? DiscoveryAccountType.SavingsAccount
                : DiscoveryAccountType.TransactionAccount;
        }

        private async Task<Dictionary<DiscoveryTransactionImportKey, int>> GetExistingTransactionCountsAsync(
            int accountId,
            DateTime transactionDateFrom,
            DateTime transactionDateTo,
            CancellationToken ct)
        {
            var existing = await GetAccountTransactions(accountId)
                .Where(x => x.Date >= transactionDateFrom && x.Date <= transactionDateTo)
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

        private async Task ReplaceTransactionFileTransactionsAsync(
            int accountId,
            IReadOnlyCollection<PdfTransaction> statementTransactions,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken ct)
        {
            if (statementTransactions.Count == 0)
            {
                await DeleteTransactionFileTransactionsInPeriodAsync(accountId, periodFrom, periodTo, ct);
                return;
            }

            await DeleteTransactionFileTransactionsInPeriodAsync(accountId, periodFrom, periodTo, ct);

            var statementTransactionKeys = statementTransactions
                .Select(DiscoveryTransactionDuplicateKey.Create)
                .ToHashSet();
            var (transactionDateFrom, transactionDateTo) = GetTransactionDateBounds(statementTransactions);
            var candidates = await GetAccountTransactions(accountId)
                .Where(x =>
                    x.ImportSource == DiscoveryTransactionImportSource.transactionsFile &&
                    x.Date >= transactionDateFrom &&
                    x.Date <= transactionDateTo &&
                    (x.Date < periodFrom || x.Date > periodTo))
                .ToListAsync(ct);
            var transactionsToReplace = candidates
                .Where(x => statementTransactionKeys.Contains(DiscoveryTransactionDuplicateKey.Create(x)))
                .ToList();

            if (transactionsToReplace.Count == 0)
            {
                return;
            }

            _db.Transactions.RemoveRange(transactionsToReplace);
            await _db.SaveChangesAsync(ct);
        }

        private Task DeleteTransactionFileTransactionsInPeriodAsync(
            int accountId,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken ct)
        {
            return GetAccountTransactions(accountId)
                .Where(x =>
                    x.ImportSource == DiscoveryTransactionImportSource.transactionsFile &&
                    x.Date >= periodFrom &&
                    x.Date <= periodTo)
                .ExecuteDeleteAsync(ct);
        }

        private IQueryable<DiscoveryTransaction> GetAccountTransactions(int accountId)
        {
            return _db.Statements
                .Where(x => x.AccountId == accountId)
                .SelectMany(x => x.Transactions)
                .Where(x => !x.ParentTransactionId.HasValue);
        }

        private static DiscoveryTransactionImportKey CreateTransactionKey(PdfTransaction transaction)
        {
            return DiscoveryTransactionDuplicateKey.Create(transaction);
        }

        private static (DateTime From, DateTime To) GetTransactionDateBounds(
            IReadOnlyCollection<PdfTransaction> transactions,
            DateTime fallbackFrom,
            DateTime fallbackTo)
        {
            return transactions.Count == 0
                ? (fallbackFrom, fallbackTo)
                : GetTransactionDateBounds(transactions);
        }

        private static (DateTime From, DateTime To) GetTransactionDateBounds(
            IReadOnlyCollection<PdfTransaction> transactions)
        {
            return (
                transactions.Min(x => AsUtcDate(x.Date)),
                transactions.Max(x => AsUtcDate(x.Date)));
        }

        private static string CleanAccountName(string? value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback.Trim() : value.Trim();
        }

        private static bool ContainsAll(string text, params string[] values)
        {
            return values.All(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        private static bool ContainsAny(string text, params string[] values)
        {
            return values.Any(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        private static void ResetStream(Stream stream)
        {
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }
        }

        private static DateTime AsUtcDate(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        }

    }
}
