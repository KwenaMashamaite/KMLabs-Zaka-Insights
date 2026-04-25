using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery
{
    public class DiscoveryStatementImporter : IDiscoveryStatementImporter
    {
        private readonly IDiscoveryPdfReader _reader;
        private readonly IDiscoveryParser _parser;
        private readonly IDiscoveryTransactionTypeResolver _resolver;
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryStatementImporter(
            IDiscoveryPdfReader reader,
            IDiscoveryParser parser,
            IDiscoveryTransactionTypeResolver resolver,
            DiscoveryBankDbContext db)
        {
            _reader = reader;
            _parser = parser;
            _resolver = resolver;
            _db = db;
        }

        public async Task ImportAsync(Stream stream, CancellationToken ct = default)
        {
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
                var typeId = await _resolver.ResolveAsync(t.Type, ct);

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

        private static DateTime AsUtcDate(DateTime date)
        {
            return DateTime.SpecifyKind(date.Date, DateTimeKind.Utc);
        }
    }
}
