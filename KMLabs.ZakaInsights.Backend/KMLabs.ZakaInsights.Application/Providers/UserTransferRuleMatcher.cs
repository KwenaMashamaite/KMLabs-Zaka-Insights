using KMLabs.ZakaInsights.Domain.Financial;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class UserTransferRuleMatcher
    {
        private const int MaximumCrossBankSettlementDays = 7;

        public static IReadOnlySet<int> FindMatchedIndexes(
            IReadOnlyList<ZInTransaction> transactions,
            IReadOnlyList<ZInTransferRule> rules)
        {
            return FindPairs(transactions, rules)
                .SelectMany(pair => new[] { pair.SourceIndex, pair.DestinationIndex })
                .ToHashSet();
        }

        public static IReadOnlyList<TransferMatchPair> FindPairs(
            IReadOnlyList<ZInTransaction> transactions,
            IReadOnlyList<ZInTransferRule> rules)
        {
            var pairs = new List<TransferMatchPair>();
            var usedDestinationIndexes = new HashSet<int>();

            foreach (var rule in rules)
            {
                var sources = transactions
                    .Select((transaction, index) => new { Transaction = transaction, Index = index })
                    .Where(item => IsSource(item.Transaction, rule))
                    .OrderBy(item => item.Transaction.Date)
                    .ThenBy(item => item.Index)
                    .ToList();
                var destinations = transactions
                    .Select((transaction, index) => new { Transaction = transaction, Index = index })
                    .Where(item => IsDestination(item.Transaction, rule))
                    .OrderBy(item => item.Transaction.Date)
                    .ThenBy(item => item.Index)
                    .ToList();

                foreach (var source in sources)
                {
                    var sourceAmount = source.Transaction.MoneyOut.GetValueOrDefault();
                    var destination = destinations.FirstOrDefault(candidate =>
                        !usedDestinationIndexes.Contains(candidate.Index) &&
                        candidate.Transaction.MoneyIn.GetValueOrDefault() == sourceAmount &&
                        DatesMatch(source.Transaction.Date, candidate.Transaction.Date, rule.Type));

                    if (destination == null)
                    {
                        continue;
                    }

                    pairs.Add(new TransferMatchPair(source.Index, destination.Index));
                    usedDestinationIndexes.Add(destination.Index);
                }
            }

            return pairs;
        }

        private static bool IsSource(ZInTransaction transaction, ZInTransferRule rule)
        {
            return transaction.MoneyOut.GetValueOrDefault() > 0m &&
                MatchesRuleScope(transaction, rule) &&
                Matches(transaction.Provider, rule.SourceProvider) &&
                Matches(transaction.AccountNumber, rule.SourceAccountNumber) &&
                Matches(transaction.Description, rule.SourceDescription) &&
                Matches(transaction.Category, rule.SourceCategory);
        }

        private static bool IsDestination(ZInTransaction transaction, ZInTransferRule rule)
        {
            return transaction.MoneyIn.GetValueOrDefault() > 0m &&
                MatchesRuleScope(transaction, rule) &&
                Matches(transaction.Provider, rule.DestinationProvider) &&
                Matches(transaction.AccountNumber, rule.DestinationAccountNumber) &&
                Matches(transaction.Description, rule.DestinationDescription) &&
                Matches(transaction.Category, rule.DestinationCategory);
        }

        private static bool MatchesRuleScope(ZInTransaction transaction, ZInTransferRule rule)
        {
            if (rule.ApplyToExistingTransactions && rule.ApplyToFutureTransactions)
            {
                return true;
            }

            var createdDate = rule.CreatedAtUtc.Date;
            return rule.ApplyToExistingTransactions
                ? transaction.Date.Date <= createdDate
                : transaction.Date.Date >= createdDate;
        }

        private static bool DatesMatch(DateTime sourceDate, DateTime destinationDate, TransferRuleType type)
        {
            var days = (destinationDate.Date - sourceDate.Date).TotalDays;
            return type == TransferRuleType.InterAccount
                ? days == 0
                : days >= 0 && days <= MaximumCrossBankSettlementDays;
        }

        private static bool Matches(string left, string right)
        {
            return string.Equals(
                left.Trim(),
                right.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
