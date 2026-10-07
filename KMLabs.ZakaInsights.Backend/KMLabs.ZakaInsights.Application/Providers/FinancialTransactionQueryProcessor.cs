using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class FinancialTransactionQueryProcessor
    {
        public static ZInTransactionQueryResult Process(
            IReadOnlyList<ZInTransaction> transactions,
            ZInTransactionFilter filter,
            Func<IReadOnlyList<ZInTransaction>, IReadOnlySet<int>>? internalTransferMatcher = null,
            bool includeUnprocessedTransactions = true)
        {
            var filtered = transactions
                .Where(transaction => includeUnprocessedTransactions || HasMoneyField(transaction))
                .Where(transaction => MatchesFlow(transaction, filter.Flow))
                .Where(transaction => MatchesRange(GetAmount(transaction), filter.MinimumAmount, filter.MaximumAmount))
                .Where(transaction => MatchesRange(transaction.MoneyIn, filter.MinimumMoneyIn, filter.MaximumMoneyIn))
                .Where(transaction => MatchesRange(transaction.MoneyOut, filter.MinimumMoneyOut, filter.MaximumMoneyOut))
                .Where(transaction => MatchesRange(transaction.Fee, filter.MinimumFee, filter.MaximumFee))
                .Where(transaction => MatchesRange(transaction.Balance, filter.MinimumBalance, filter.MaximumBalance))
                .ToList();

            if (internalTransferMatcher != null)
            {
                var reportableTransactions = filtered
                    .Select((transaction, index) => new { transaction, index })
                    .Where(item => item.transaction.IsReportable)
                    .ToList();
                var matchedIndexes = internalTransferMatcher(reportableTransactions.Select(item => item.transaction).ToList());
                foreach (var matchedIndex in matchedIndexes)
                {
                    if (matchedIndex >= 0 && matchedIndex < reportableTransactions.Count)
                    {
                        var filteredIndex = reportableTransactions[matchedIndex].index;
                        filtered[filteredIndex] = filtered[filteredIndex] with
                        {
                            IsMatchedInternalTransfer = true
                        };
                    }
                }
            }

            var aggregateTransactions = filtered
                .Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer)
                .ToList();
            var matchedSplitParentIds = filtered
                .Where(transaction =>
                    transaction.IsMatchedInternalTransfer &&
                    transaction.ParentTransactionId.HasValue)
                .Select(transaction => transaction.ParentTransactionId!.Value)
                .ToHashSet();
            var aggregateFeeTransactions = filtered
                .Where(transaction =>
                    !transaction.ParentTransactionId.HasValue &&
                    !transaction.IsMatchedInternalTransfer &&
                    !matchedSplitParentIds.Contains(transaction.Id))
                .ToList();

            return new ZInTransactionQueryResult(
                filtered,
                BuildSummaries(aggregateTransactions, aggregateFeeTransactions));
        }

        private static bool MatchesFlow(ZInTransaction transaction, ZInTransactionFlow? flow)
        {
            return flow switch
            {
                ZInTransactionFlow.MoneyIn => transaction.MoneyIn.HasValue && transaction.MoneyIn.Value != 0m,
                ZInTransactionFlow.MoneyOut =>
                    (transaction.MoneyOut.HasValue && transaction.MoneyOut.Value != 0m) ||
                    (transaction.Fee.HasValue && transaction.Fee.Value != 0m),
                _ => true
            };
        }

        private static bool HasMoneyField(ZInTransaction transaction)
        {
            return transaction.MoneyIn.HasValue ||
                transaction.MoneyOut.HasValue ||
                transaction.Fee.HasValue;
        }

        private static bool MatchesRange(decimal? value, decimal? minimum, decimal? maximum)
        {
            if (!minimum.HasValue && !maximum.HasValue)
            {
                return true;
            }

            var amount = Math.Abs(value ?? 0m);
            return (!minimum.HasValue || amount >= minimum.Value) &&
                (!maximum.HasValue || amount <= maximum.Value);
        }

        private static decimal GetAmount(ZInTransaction transaction)
        {
            return Math.Abs(transaction.MoneyIn ?? transaction.MoneyOut ?? transaction.Fee ?? 0m);
        }

        private static IReadOnlyList<TransactionSummary> BuildSummaries(
            IReadOnlyList<ZInTransaction> transactions,
            IReadOnlyList<ZInTransaction> feeTransactions)
        {
            var moneyIn = BuildSummary("Money in", transactions, transaction => transaction.MoneyIn ?? 0m);
            var moneyOut = BuildSummary("Money out", transactions, transaction => transaction.MoneyOut ?? 0m);
            var fees = BuildSummary("Fees", feeTransactions, transaction => transaction.Fee ?? 0m);
            var netMovement = BuildNetMovementSummary(transactions, feeTransactions);

            return [moneyIn, moneyOut, fees, netMovement];
        }

        private static TransactionSummary BuildNetMovementSummary(
            IEnumerable<ZInTransaction> transactions,
            IEnumerable<ZInTransaction> feeTransactions)
        {
            var amounts = transactions
                .Select(transaction => new
                {
                    transaction.Category,
                    Amount = (transaction.MoneyIn ?? 0m) - (transaction.MoneyOut ?? 0m)
                })
                .Concat(feeTransactions.Select(transaction => new
                {
                    transaction.Category,
                    Amount = -(transaction.Fee ?? 0m)
                }));
            var items = amounts
                .GroupBy(item => item.Category)
                .Select(group => new TransactionSummaryItem(group.Key, group.Sum(item => item.Amount)))
                .Where(item => item.Amount != 0m)
                .OrderByDescending(item => Math.Abs(item.Amount))
                .ToList();

            return new TransactionSummary("Net movement", items.Sum(item => item.Amount), items);
        }

        private static TransactionSummary BuildSummary(
            string name,
            IEnumerable<ZInTransaction> transactions,
            Func<ZInTransaction, decimal> amountSelector)
        {
            var items = transactions
                .GroupBy(transaction => transaction.Category)
                .Select(group => new TransactionSummaryItem(group.Key, group.Sum(amountSelector)))
                .Where(item => item.Amount != 0m)
                .OrderByDescending(item => Math.Abs(item.Amount))
                .ToList();

            return new TransactionSummary(name, items.Sum(item => item.Amount), items);
        }
    }
}
