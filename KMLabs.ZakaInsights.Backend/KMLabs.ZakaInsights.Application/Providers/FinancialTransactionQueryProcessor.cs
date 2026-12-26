using KMLabs.ZakaInsights.DTOs.Banking.Common;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class FinancialTransactionQueryProcessor
    {
        public static ZInTransactionQueryResult Process(
            IReadOnlyList<ZInTransaction> transactions,
            ZInTransactionFilter filter,
            Func<IReadOnlyList<ZInTransaction>, IReadOnlyList<TransferMatchPair>>? internalTransferMatcher = null,
            bool includeUnprocessedTransactions = true,
            Func<IReadOnlyList<ZInTransaction>, IReadOnlyList<TransferMatchPair>>? crossBankTransferMatcher = null)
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

            ApplyTransferMatches(filtered, internalTransferMatcher, false);
            ApplyTransferMatches(filtered, crossBankTransferMatcher, true);

            var aggregateTransactions = filtered
                .Where(transaction => transaction.IsReportable && !transaction.IsMatchedInternalTransfer)
                .ToList();
            var matchedSplitParentIds = filtered
                .Where(transaction =>
                    transaction.IsMatchedInternalTransfer &&
                    transaction.ParentTransactionId.HasValue)
                .Select(transaction => (transaction.Provider, transaction.AccountNumber, Id: transaction.ParentTransactionId!.Value))
                .ToHashSet();
            var aggregateFeeTransactions = filtered
                .Where(transaction =>
                    !transaction.ParentTransactionId.HasValue &&
                    !transaction.IsMatchedInternalTransfer &&
                    !matchedSplitParentIds.Contains((transaction.Provider, transaction.AccountNumber, transaction.Id)))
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

        private static void ApplyTransferMatches(
            IList<ZInTransaction> transactions,
            Func<IReadOnlyList<ZInTransaction>, IReadOnlyList<TransferMatchPair>>? matcher,
            bool isCrossBank)
        {
            if (matcher == null)
            {
                return;
            }

            var candidates = transactions
                .Select((transaction, index) => new { transaction, index })
                .Where(item => item.transaction.IsReportable && !item.transaction.IsMatchedInternalTransfer)
                .ToList();
            var candidateTransactions = candidates
                .Select(item => item.transaction)
                .ToList();
            var matchIds = TransferMatchGroups.Build(candidateTransactions, matcher(candidateTransactions));

            foreach (var (matchedIndex, matchId) in matchIds)
            {
                var transactionIndex = candidates[matchedIndex].index;
                transactions[transactionIndex] = transactions[transactionIndex] with
                {
                    IsMatchedInternalTransfer = true,
                    IsMatchedCrossBankTransfer = isCrossBank,
                    TransferMatchId = matchId
                };
            }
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
