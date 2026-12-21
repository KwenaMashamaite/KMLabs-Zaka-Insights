using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class CapitecInternalTransferMatcher
    {
        private static readonly Regex OutgoingPattern = new(
            @"^\s*banking\s+app\s+transfer\s+to\s+(?<account>.+?)\s*:\s*transfer(?:\s+(?<reference>.+?))?\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        private static readonly Regex IncomingPattern = new(
            @"^\s*banking\s+app\s+transfer\s+received\s+from\s+(?<account>.+?)\s*:\s*transfer(?:\s+(?<reference>.+?))?\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static IReadOnlySet<int> FindMatchedIndexes(
            IReadOnlyList<CapitecInternalTransferCandidate> transactions)
        {
            return FindPairs(transactions)
                .SelectMany(pair => new[] { pair.SourceIndex, pair.DestinationIndex })
                .ToHashSet();
        }

        public static IReadOnlyList<TransferMatchPair> FindPairs(
            IReadOnlyList<CapitecInternalTransferCandidate> transactions)
        {
            var parsed = transactions
                .Select(Parse)
                .Where(transfer => transfer != null)
                .Select(transfer => transfer!)
                .ToList();

            var incoming = parsed
                .Where(transfer => transfer.IsMoneyIn)
                .ToList();
            var usedIncomingIndexes = new HashSet<int>();
            var pairs = new List<TransferMatchPair>();

            foreach (var outgoing in parsed.Where(transfer => !transfer.IsMoneyIn))
            {
                var match = incoming
                    .Where(candidate =>
                        !usedIncomingIndexes.Contains(candidate.Index) &&
                        candidate.Date.Date == outgoing.Date.Date &&
                        !string.Equals(candidate.AccountNumber, outgoing.AccountNumber, StringComparison.OrdinalIgnoreCase) &&
                        AmountsMatch(outgoing.Amount, candidate.Amount) &&
                        TransferReferencesMatch(outgoing.TransferReference, candidate.TransferReference))
                    .OrderBy(candidate => Math.Abs(candidate.Amount - outgoing.Amount))
                    .FirstOrDefault(candidate => ReferencesMatch(outgoing.AccountReference, candidate.AccountReference) ||
                        IsTransferAccountReference(outgoing.AccountReference) ||
                        IsTransferAccountReference(candidate.AccountReference));

                if (match == null)
                {
                    continue;
                }

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedIncomingIndexes.Add(match.Index);
            }

            return pairs;
        }

        private static ParsedTransfer? Parse(CapitecInternalTransferCandidate transaction)
        {
            var outgoing = OutgoingPattern.Match(transaction.Description);
            if (outgoing.Success && !transaction.IsMoneyIn)
            {
                return ToParsedTransfer(
                    transaction,
                    outgoing.Groups["account"].Value,
                    outgoing.Groups["reference"].Value);
            }

            var incoming = IncomingPattern.Match(transaction.Description);
            if (incoming.Success && transaction.IsMoneyIn)
            {
                return ToParsedTransfer(
                    transaction,
                    incoming.Groups["account"].Value,
                    incoming.Groups["reference"].Value);
            }

            return null;
        }

        private static ParsedTransfer ToParsedTransfer(
            CapitecInternalTransferCandidate transaction,
            string accountReference,
            string transferReference)
        {
            return new ParsedTransfer(
                transaction.Index,
                transaction.AccountNumber,
                NormalizeReference(accountReference),
                NormalizeReference(transferReference),
                transaction.Date,
                Math.Abs(transaction.Amount),
                transaction.IsMoneyIn);
        }

        private static bool AmountsMatch(decimal left, decimal right)
        {
            return left == right;
        }

        private static bool ReferencesMatch(string left, string right)
        {
            return left.Contains(right, StringComparison.OrdinalIgnoreCase) ||
                right.Contains(left, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TransferReferencesMatch(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return true;
            }

            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTransferAccountReference(string value)
        {
            return value.Contains("account", StringComparison.OrdinalIgnoreCase) ||
                value.Contains("card", StringComparison.OrdinalIgnoreCase) ||
                value.Contains("saving", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeReference(string value)
        {
            return Regex.Replace(value.Trim(), @"\s+", " ");
        }

        private sealed record ParsedTransfer(
            int Index,
            string AccountNumber,
            string AccountReference,
            string TransferReference,
            DateTime Date,
            decimal Amount,
            bool IsMoneyIn);
    }

    internal sealed record CapitecInternalTransferCandidate(
        int Index,
        string AccountNumber,
        DateTime Date,
        string Description,
        decimal Amount,
        bool IsMoneyIn);
}
