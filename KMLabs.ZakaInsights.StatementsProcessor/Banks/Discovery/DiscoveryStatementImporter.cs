using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Enums;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Reader;
using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery
{
    public class DiscoveryStatementImporter
    {
        private readonly DiscoveryPdfReader _reader;
        private readonly DiscoveryParser _parser;
        private readonly DiscoveryTransactionTypeResolver _resolver;
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryStatementImporter(
            DiscoveryPdfReader reader,
            DiscoveryParser parser,
            DiscoveryTransactionTypeResolver resolver,
            DiscoveryBankDbContext db)
        {
            _reader = reader;
            _parser = parser;
            _resolver = resolver;
            _db = db;
        }

        public async Task ImportAsync(Stream stream)
        {
            var lines = _reader.ReadLines(stream);
            var parsed = _parser.Parse(lines);

            var account = await _db.Accounts
                .FirstOrDefaultAsync(x => x.AccountNumber == parsed.AccountNumber);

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
                await _db.SaveChangesAsync();
            }

            var transactions = new List<DiscoveryTransaction>();

            foreach (var t in parsed.Transactions)
            {
                var typeId = await _resolver.ResolveAsync(t.Details);

                transactions.Add(new DiscoveryTransaction
                {
                    Date = t.Date,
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
                    StatementDate = parsed.StatementDate,
                    PeriodFrom = parsed.PeriodFrom,
                    PeriodTo = parsed.PeriodTo,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    CreditLimit = parsed.CreditLimit,
                    MinimumAmountDue = parsed.MinimumDue,
                    PaymentDate = parsed.PaymentDate,
                    Transactions = transactions
                });
            }
            else
            {
                _db.TransactionAccountStatements.Add(new DiscoveryTransactionAccountStatement
                {
                    AccountId = account.Id,
                    Name = parsed.Name,
                    StatementDate = parsed.StatementDate,
                    PeriodFrom = parsed.PeriodFrom,
                    PeriodTo = parsed.PeriodTo,
                    OpeningBalance = parsed.OpeningBalance,
                    ClosingBalance = parsed.ClosingBalance,
                    Transactions = transactions
                });
            }

            await _db.SaveChangesAsync();
        }
    }
}
