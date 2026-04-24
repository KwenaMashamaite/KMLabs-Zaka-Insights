using KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities;
using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Persistance
{
    public class CapitecStatementHandler
    {
        private readonly CapitecBankDbContext _db;

        public CapitecStatementHandler(CapitecBankDbContext db)
        {
            _db = db;
        }

        public async Task HandleAsync(StatementData data, CancellationToken ct = default)
        {
            // ================================
            // 🔹 1. ACCOUNT + ACCOUNT TYPE
            // ================================

            // Ensure AccountType exists (you can seed this instead if preferred)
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

            // Resolve Account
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

            // ================================
            // 🔹 2. CREATE STATEMENT
            // ================================

            var statement = new Statement
            {
                AccountId = account.Id,
                FromDate = data.FromDate,
                ToDate = data.ToDate,
                PrintDate = data.PrintDate,
                OpeningBalance = data.OpeningBalance,
                ClosingBalance = data.ClosingBalance,
                AvailableBalance = data.AvailableBalance
            };

            // ================================
            // 🔹 3. CLASSIFICATIONS CACHE
            // ================================

            var classifications = await _db.Classifications
                .ToDictionaryAsync(c => c.Name, ct);

            // ================================
            // 🔹 4. TRANSACTIONS
            // ================================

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

                statement.Transactions.Add(new Transaction
                {
                    Statement = statement,
                    Date = tx.Date,
                    Description = tx.Description,
                    MoneyIn = tx.MoneyIn,
                    MoneyOut = tx.MoneyOut,
                    Fee = tx.Fee,
                    Balance = tx.Balance,
                    ClassificationId = classification.Id
                });
            }

            // ================================
            // 🔹 5. SUMMARY GROUPS CACHE
            // ================================

            var summaryGroups = await _db.SummaryGroups
                .ToDictionaryAsync(g => g.Name, ct);

            // ================================
            // 🔹 6. SUMMARIES (GROUP → ITEMS)
            // ================================

            foreach (var group in data.Summaries)
            {
                // Resolve SummaryGroup
                if (!summaryGroups.TryGetValue(group.GroupName, out var summaryGroup))
                {
                    summaryGroup = new SummaryGroup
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

            // ================================
            // 🔹 7. SAVE EVERYTHING
            // ================================

            _db.Statements.Add(statement);

            await _db.SaveChangesAsync(ct);
        }
    }
}
