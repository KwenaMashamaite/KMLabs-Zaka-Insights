using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.Domain.Providers;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class CrossBankTransferMatcher
    {
        private static readonly Regex CapitecDiscoveryOutPattern = new(
            @"^\s*banking\s+app\s+external\s+(?:payshap\s+)?payment\s*:\s*discovery\s+bank\s+acc\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private const int MaximumSettlementDays = 7;

        public static IReadOnlySet<int> FindMatchedIndexes(
            IReadOnlyList<ZInTransaction> transactions)
        {
            return FindPairs(transactions)
                .SelectMany(pair => new[] { pair.SourceIndex, pair.DestinationIndex })
                .ToHashSet();
        }

        public static IReadOnlyList<TransferMatchPair> FindPairs(
            IReadOnlyList<ZInTransaction> transactions)
        {
            var capitecOut = transactions
                .Select((transaction, index) => new { Transaction = transaction, Index = index })
                .Where(item => IsCapitecToDiscoveryOut(item.Transaction))
                .ToList();

            var discoveryIn = transactions
                .Select((transaction, index) => new { Transaction = transaction, Index = index })
                .Where(item => IsDiscoveryMoneyIn(item.Transaction))
                .ToList();

            var usedDiscoveryIndexes = new HashSet<int>();
            var pairs = new List<TransferMatchPair>();

            foreach (var outgoing in capitecOut)
            {
                var amount = outgoing.Transaction.MoneyOut.GetValueOrDefault();
                var match = discoveryIn.FirstOrDefault(candidate =>
                    !usedDiscoveryIndexes.Contains(candidate.Index) &&
                    IsWithinSettlementWindow(outgoing.Transaction.Date, candidate.Transaction.Date) &&
                    candidate.Transaction.MoneyIn.GetValueOrDefault() == amount);

                if (match == null)
                {
                    continue;
                }

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedDiscoveryIndexes.Add(match.Index);
            }

            return pairs;
        }

        private static bool IsCapitecToDiscoveryOut(ZInTransaction transaction)
        {
            return IsProvider(transaction, FinancialProviders.Capitec) &&
                transaction.MoneyOut.GetValueOrDefault() > 0m &&
                CapitecDiscoveryOutPattern.IsMatch(transaction.Description);
        }

        private static bool IsDiscoveryMoneyIn(ZInTransaction transaction)
        {
            return IsProvider(transaction, FinancialProviders.Discovery) &&
                transaction.MoneyIn.GetValueOrDefault() > 0m;
        }

        private static bool IsWithinSettlementWindow(DateTime outgoingDate, DateTime incomingDate)
        {
            var days = (incomingDate.Date - outgoingDate.Date).TotalDays;
            return days >= 0 && days <= MaximumSettlementDays;
        }

        private static bool IsProvider(ZInTransaction transaction, FinancialProvider provider)
        {
            return string.Equals(transaction.Provider, provider.Key, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(transaction.Provider, provider.Name, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(transaction.Provider, provider.DisplayName, StringComparison.OrdinalIgnoreCase);
        }
    }
}
