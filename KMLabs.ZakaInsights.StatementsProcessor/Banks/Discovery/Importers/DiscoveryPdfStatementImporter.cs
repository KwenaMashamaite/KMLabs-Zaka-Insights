using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using KMLabs.ZakaInsights.StatementsImporter.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Importers
{
    internal class DiscoveryPdfStatementImporter : IStatementImporter
    {
        private readonly IDiscoveryPdfReader _reader;
        private readonly IDiscoveryPdfParser _parser;
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryPdfStatementImporter(
            IDiscoveryPdfReader reader,
            IDiscoveryPdfParser parser,
            DiscoveryBankDbContext db)
        {
            _reader = reader;
            _parser = parser;
            _db = db;
        }

        public StatementProvider Provider => StatementProvider.Discovery;

        public Enum ImportType => DiscoveryStatementImportType.Pdf;

        public async Task ImportAsync(Stream stream, CancellationToken ct = default)
        {
            EnsureDiscoveryStatement(stream);
            ResetStream(stream);

            var lines = _reader.ReadLines(stream);
            var parsed = _parser.Parse(lines);

            var account = await _db.Accounts
                .FirstOrDefaultAsync(x => x.AccountNumber == parsed.AccountNumber, ct);

            if (account == null)
            {
                account = new DiscoveryAccount
                {
                    AccountNumber = parsed.AccountNumber,
                    AccountType = parsed.IsCredit
                        ? DiscoveryAccountType.CreditCard
                        : DiscoveryAccountType.TransactionAccount
                };

                _db.Accounts.Add(account);
                await _db.SaveChangesAsync(ct);
            }

            var statementDate = AsUtcDate(parsed.StatementDate);
            var periodFrom = AsUtcDate(parsed.PeriodFrom);
            var periodTo = AsUtcDate(parsed.PeriodTo);

            await RejectOverlappingStatementAsync(
                account.Id,
                parsed.AccountNumber,
                parsed.IsCredit,
                periodFrom,
                periodTo,
                ct);

            var transactions = new List<DiscoveryTransaction>();

            foreach (var t in parsed.Transactions)
            {
                var typeId = await FindOrCreateTransactionTypeIdAsync(t.Type, ct);

                transactions.Add(new DiscoveryTransaction
                {
                    Date = AsUtcDate(t.Date),
                    Type = t.Type,
                    CardNumberMasked = t.CardNumberMasked,
                    Details = t.Details,
                    Amount = t.Amount,
                    IsCredit = t.IsCredit,
                    TransactionTypeId = typeId
                });
            }

            if (parsed.IsCredit)
            {
                _db.CreditCardStatements.Add(new DiscoveryCreditCardStatement
                {
                    AccountId = account.Id,
                    Name = parsed.Name,
                    StatementDate = statementDate,
                    PeriodFrom = periodFrom,
                    PeriodTo = periodTo,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    CreditLimit = parsed.CreditLimit,
                    MinimumAmountDue = parsed.MinimumDue,
                    FullPaymentDue = parsed.FullPaymentDue,
                    PaymentDate = AsUtcDate(parsed.PaymentDate),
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
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    Transactions = transactions
                });
            }

            await _db.SaveChangesAsync(ct);
        }

        private void EnsureDiscoveryStatement(Stream stream)
        {
            try
            {
                var lines = _reader.ReadLines(stream);
                var text = string.Join(" ", lines);

                var isDiscoveryStatement =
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

        public async Task<int> FindOrCreateTransactionTypeIdAsync(string type, CancellationToken ct = default)
        {
            var name = type.Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Transaction type is required.");

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(x => x.Name == name, ct);
            if (existing != null) return existing.Id;

            var transactionType = new DiscoveryTransactionType { Name = name };
            _db.TransactionTypes.Add(transactionType);
            await _db.SaveChangesAsync(ct);

            return transactionType.Id;
        }

        private async Task RejectOverlappingStatementAsync(
            int accountId,
            string accountNumber,
            bool isCredit,
            DateTime periodFrom,
            DateTime periodTo,
            CancellationToken ct)
        {
            var existingRanges = await GetExistingStatementRangesAsync(accountId, isCredit, ct);

            if (!StatementRangeDetector.HasOverlap(periodFrom, periodTo, existingRanges))
            {
                return;
            }

            var suggestedRanges = StatementRangeDetector.GetSuggestedRanges(periodFrom, periodTo, existingRanges);

            throw new DuplicateStatementRangeException(
                $"Discovery statement for account {accountNumber} from {periodFrom:dd MMM yyyy} to {periodTo:dd MMM yyyy} overlaps with an already imported statement.",
                suggestedRanges);
        }

        private async Task<List<StatementDateRange>> GetExistingStatementRangesAsync(
            int accountId,
            bool isCredit,
            CancellationToken ct)
        {
            if (isCredit)
            {
                var existing = await _db.CreditCardStatements
                    .Where(x => x.AccountId == accountId)
                    .Select(x => new { x.PeriodFrom, x.PeriodTo })
                    .ToListAsync(ct);

                return existing
                    .Select(x => new StatementDateRange(x.PeriodFrom, x.PeriodTo))
                    .ToList();
            }

            var transactionExisting = await _db.TransactionAccountStatements
                .Where(x => x.AccountId == accountId)
                .Select(x => new { x.PeriodFrom, x.PeriodTo })
                .ToListAsync(ct);

            return transactionExisting
                .Select(x => new StatementDateRange(x.PeriodFrom, x.PeriodTo))
                .ToList();
        }

        private static bool ContainsAll(string text, params string[] values)
        {
            return values.All(value => text.Contains(value, StringComparison.OrdinalIgnoreCase));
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
