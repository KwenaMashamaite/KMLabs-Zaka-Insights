using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class DiscoveryInternalTransferMatcher
    {
        private static readonly Regex TransferPattern = new(
            @"^\s*inter\s+account\s+transfer\s+(?<direction>to|from)\s+account(?<reference>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static IReadOnlySet<int> FindMatchedIndexes(
            IReadOnlyList<DiscoveryInternalTransferCandidate> transactions)
        {
            var parsed = transactions
                .Select(Parse)
                .Where(transfer => transfer != null)
                .Select(transfer => transfer!)
                .ToList();

            var incoming = parsed
                .Where(transfer => transfer.IsMoneyIn && transfer.Direction == TransferDirection.From)
                .ToList();
            var usedIncomingIndexes = new HashSet<int>();
            var matchedIndexes = new HashSet<int>();

            foreach (var outgoing in parsed.Where(transfer =>
                         !transfer.IsMoneyIn && transfer.Direction == TransferDirection.To))
            {
                var match = incoming.FirstOrDefault(candidate =>
                    !usedIncomingIndexes.Contains(candidate.Index) &&
                    candidate.Date.Date == outgoing.Date.Date &&
                    candidate.Amount == outgoing.Amount &&
                    !string.Equals(candidate.AccountNumber, outgoing.AccountNumber, StringComparison.OrdinalIgnoreCase) &&
                    candidate.AccountSuffix == outgoing.ReferencedAccountSuffix &&
                    candidate.ReferencedAccountSuffix == outgoing.AccountSuffix);

                if (match == null)
                {
                    continue;
                }

                matchedIndexes.Add(outgoing.Index);
                matchedIndexes.Add(match.Index);
                usedIncomingIndexes.Add(match.Index);
            }

            return matchedIndexes;
        }

        private static ParsedTransfer? Parse(DiscoveryInternalTransferCandidate transaction)
        {
            var match = TransferPattern.Match(transaction.Description);
            if (!match.Success)
            {
                return null;
            }

            var accountSuffix = LastFourDigits(transaction.AccountNumber);
            var referencedAccountSuffix = LastFourDigits(match.Groups["reference"].Value);
            if (accountSuffix == null || referencedAccountSuffix == null)
            {
                return null;
            }

            return new ParsedTransfer(
                transaction.Index,
                transaction.AccountNumber,
                accountSuffix,
                referencedAccountSuffix,
                transaction.Date,
                Math.Abs(transaction.Amount),
                transaction.IsMoneyIn,
                string.Equals(match.Groups["direction"].Value, "from", StringComparison.OrdinalIgnoreCase)
                    ? TransferDirection.From
                    : TransferDirection.To);
        }

        private static string? LastFourDigits(string value)
        {
            var digits = new string(value.Where(char.IsDigit).ToArray());
            return digits.Length < 4 ? null : digits[^4..];
        }

        private enum TransferDirection
        {
            To,
            From
        }

        private sealed record ParsedTransfer(
            int Index,
            string AccountNumber,
            string AccountSuffix,
            string ReferencedAccountSuffix,
            DateTime Date,
            decimal Amount,
            bool IsMoneyIn,
            TransferDirection Direction);
    }

    internal sealed record DiscoveryInternalTransferCandidate(
        int Index,
        string AccountNumber,
        DateTime Date,
        string Description,
        decimal Amount,
        bool IsMoneyIn);
}
