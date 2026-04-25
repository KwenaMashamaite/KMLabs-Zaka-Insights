using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using KMLabs.ZakaInsights.StatementsImporter.Core.Exceptions;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using Microsoft.EntityFrameworkCore;
using CapitecStatement = KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Models.Pdf.Statement;
using StatementEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Statement;
using SummaryGroupEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.SummaryGroup;
using TransactionEntity = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Transaction;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance
{
    public class CapitecStatementHandler : ICapitecStatementHandler
    {
        private readonly CapitecBankDbContext _db;

        public CapitecStatementHandler(CapitecBankDbContext db)
        {
            _db = db;
        }

        public async Task HandleAsync(CapitecStatement data, CancellationToken ct = default)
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
                .FirstOrDefaultAsync(x => x.AccountNumber == data.AccountNumber, ct);

            if (account == null)
            {
                account = new Account
                {
                    AccountNumber = data.AccountNumber,
                    AccountTypeId = accountType.Id
                };

                _db.Accounts.Add(account);
                await _db.SaveChangesAsync(ct);
            }

            var fromDate = AsUtc(data.FromDate);
            var toDate = AsUtc(data.ToDate);
            var printDate = AsUtc(data.PrintDate);

            await RejectOverlappingStatementAsync(account.Id, data.AccountNumber, fromDate, toDate, ct);

            var statement = new StatementEntity
            {
                AccountId = account.Id,
                FromDate = fromDate,
                ToDate = toDate,
                PrintDate = printDate,
                OpeningBalance = data.OpeningBalance,
                ClosingBalance = data.ClosingBalance,
                AvailableBalance = data.AvailableBalance
            };

            var classifications = await _db.Classifications
                .ToDictionaryAsync(c => c.Name, ct);

            foreach (var tx in data.Transactions)
            {
                if (!classifications.TryGetValue(tx.Classification, out var classification))
                {
                    classification = new Classification
                    {
                        Name = tx.Classification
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

            var summaryGroups = await _db.SummaryGroups
                .ToDictionaryAsync(g => g.Name, ct);

            foreach (var group in data.Summaries)
            {
                if (!summaryGroups.TryGetValue(group.GroupName, out var summaryGroup))
                {
                    summaryGroup = new SummaryGroupEntity
                    {
                        Name = group.GroupName
                    };

                    _db.SummaryGroups.Add(summaryGroup);
                    await _db.SaveChangesAsync(ct);

                    summaryGroups[group.GroupName] = summaryGroup;
                }

                var issuedSummary = new StatementIssuedSummary
                {
                    Statement = statement,
                    SummaryGroupId = summaryGroup.Id,
                    Total = group.Total
                };

                foreach (var item in group.Items)
                {
                    if (!classifications.TryGetValue(item.Classification, out var classification))
                    {
                        classification = new Classification
                        {
                            Name = item.Classification
                        };

                        _db.Classifications.Add(classification);
                        await _db.SaveChangesAsync(ct);

                        classifications[item.Classification] = classification;
                    }

                    issuedSummary.Items.Add(new StatementIssuedSummaryItem
                    {
                        StatementIssuedSummary = issuedSummary,
                        ClassificationId = classification.Id,
                        Amount = item.Amount
                    });
                }

                statement.IssuedSummaries.Add(issuedSummary);
            }

            _db.Statements.Add(statement);

            await _db.SaveChangesAsync(ct);
        }

        private async Task RejectOverlappingStatementAsync(
            int accountId,
            string accountNumber,
            DateTime fromDate,
            DateTime toDate,
            CancellationToken ct)
        {
            var existing = await _db.Statements
                .Where(x => x.AccountId == accountId)
                .Select(x => new { x.FromDate, x.ToDate })
                .ToListAsync(ct);

            var existingRanges = existing
                .Select(x => new StatementDateRange(x.FromDate, x.ToDate))
                .ToList();

            if (!StatementRangeDetector.HasOverlap(fromDate, toDate, existingRanges))
            {
                return;
            }

            var suggestedRanges = StatementRangeDetector.GetSuggestedRanges(fromDate, toDate, existingRanges);

            throw new DuplicateStatementRangeException(
                $"Capitec statement for account {accountNumber} from {fromDate:dd MMM yyyy} to {toDate:dd MMM yyyy} overlaps with an already imported statement.",
                suggestedRanges);
        }

        private static DateTime AsUtc(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }
    }
}
