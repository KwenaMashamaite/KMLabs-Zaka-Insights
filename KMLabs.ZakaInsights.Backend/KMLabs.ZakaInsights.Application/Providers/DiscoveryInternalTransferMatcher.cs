using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class DiscoveryInternalTransferMatcher
    {
        private static readonly Regex TransferPattern = new(
            @"^\s*inter\s+account\s+transfer\s+(?<direction>to|from)\s+account(?<reference>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex DiscoveryDebitOrderPattern = new(
            @"^\s*discbank\s+(?<reference>\d[\d\s-]*)\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex InterestCashbackAdjustmentPattern = new(
            @"^\s*(?<rate>\d+(?:\.\d+)?)%\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex InterestCashbackRewardPattern = new(
            @"^\s*(?<rate>\d+(?:\.\d+)?)%\s+dynamic\s+interest\s+cashback\s+adjustment\s+at\s*$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex AvailableBalanceTransferPattern = new(
            @"^\s*transfer\s+from\s+available\s+balance\s+to\s+account(?<reference>.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static IReadOnlySet<int> FindMatchedIndexes(
            IReadOnlyList<DiscoveryInternalTransferCandidate> transactions)
        {
            return FindPairs(transactions)
                .SelectMany(pair => new[] { pair.SourceIndex, pair.DestinationIndex })
                .ToHashSet();
        }

        public static IReadOnlyList<TransferMatchPair> FindPairs(
            IReadOnlyList<DiscoveryInternalTransferCandidate> transactions)
        {
            var parsed = transactions
                .Select(Parse)
                .Where(transfer => transfer != null)
                .Select(transfer => transfer!)
                .ToList();

            var incoming = parsed
                .Where(transfer =>
                    transfer.IsMoneyIn &&
                    transfer.Kind == TransferKind.AccountTransfer &&
                    transfer.Direction == TransferDirection.From)
                .ToList();
            var usedIncomingIndexes = new HashSet<int>();
            var pairs = new List<TransferMatchPair>();

            foreach (var outgoing in parsed.Where(transfer =>
                         !transfer.IsMoneyIn &&
                         transfer.Kind == TransferKind.AccountTransfer &&
                         transfer.Direction == TransferDirection.To))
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

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedIncomingIndexes.Add(match.Index);
            }

            var debitOrderIncoming = parsed
                .Where(transfer => transfer.IsMoneyIn && transfer.Kind == TransferKind.DebitOrder)
                .ToList();
            var usedDebitOrderIncomingIndexes = new HashSet<int>();

            foreach (var outgoing in parsed.Where(transfer =>
                         !transfer.IsMoneyIn && transfer.Kind == TransferKind.DebitOrder))
            {
                var match = debitOrderIncoming.FirstOrDefault(candidate =>
                    !usedDebitOrderIncomingIndexes.Contains(candidate.Index) &&
                    candidate.Date.Date == outgoing.Date.Date &&
                    candidate.Amount == outgoing.Amount &&
                    !string.Equals(candidate.AccountNumber, outgoing.AccountNumber, StringComparison.OrdinalIgnoreCase) &&
                    DebitOrderReferencesMatch(outgoing, candidate));

                if (match == null)
                {
                    continue;
                }

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedDebitOrderIncomingIndexes.Add(match.Index);
            }

            var interestAdjustmentIncoming = parsed
                .Where(transfer => transfer.IsMoneyIn && transfer.Kind == TransferKind.InterestCashbackAdjustment)
                .ToList();
            var usedInterestAdjustmentIncomingIndexes = new HashSet<int>();

            foreach (var outgoing in parsed.Where(transfer =>
                         !transfer.IsMoneyIn && transfer.Kind == TransferKind.InterestCashbackAdjustment))
            {
                var match = interestAdjustmentIncoming.FirstOrDefault(candidate =>
                    !usedInterestAdjustmentIncomingIndexes.Contains(candidate.Index) &&
                    candidate.Date.Date == outgoing.Date.Date &&
                    candidate.Amount == outgoing.Amount &&
                    string.Equals(candidate.AccountNumber, outgoing.AccountNumber, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(candidate.ReferencedAccountSuffix, outgoing.ReferencedAccountSuffix, StringComparison.OrdinalIgnoreCase));

                if (match == null)
                {
                    continue;
                }

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedInterestAdjustmentIncomingIndexes.Add(match.Index);
            }

            var overduePaymentIncoming = parsed
                .Where(transfer =>
                    transfer.IsMoneyIn &&
                    transfer.Kind == TransferKind.CreditCardOverduePayment)
                .ToList();
            var usedOverduePaymentIncomingIndexes = new HashSet<int>();

            foreach (var outgoing in parsed.Where(transfer =>
                         !transfer.IsMoneyIn &&
                         transfer.Kind == TransferKind.CreditCardOverduePayment))
            {
                var match = overduePaymentIncoming.FirstOrDefault(candidate =>
                    !usedOverduePaymentIncomingIndexes.Contains(candidate.Index) &&
                    candidate.Date.Date == outgoing.Date.Date &&
                    candidate.Amount == outgoing.Amount &&
                    !string.Equals(
                        candidate.AccountNumber,
                        outgoing.AccountNumber,
                        StringComparison.OrdinalIgnoreCase) &&
                    outgoing.ReferencedAccountSuffix == candidate.AccountSuffix);

                if (match == null)
                {
                    continue;
                }

                pairs.Add(new TransferMatchPair(outgoing.Index, match.Index));
                usedOverduePaymentIncomingIndexes.Add(match.Index);
            }

            return pairs;
        }

        private static ParsedTransfer? ParseDebitOrder(DiscoveryInternalTransferCandidate transaction)
        {
            if (!string.Equals(transaction.Category, "Debit Order", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            var accountSuffix = LastFourDigits(transaction.AccountNumber);
            if (accountSuffix == null)
            {
                return null;
            }

            var referencedAccountSuffix =
                DiscoveryDebitOrderPattern.Match(transaction.Description) is { Success: true } match
                    ? LastFourDebitOrderReferenceDigits(match.Groups["reference"].Value)
                    : null;

            return new ParsedTransfer(
                transaction.Index,
                transaction.AccountNumber,
                accountSuffix,
                referencedAccountSuffix,
                transaction.Date,
                Math.Abs(transaction.Amount),
                transaction.IsMoneyIn,
                TransferKind.DebitOrder,
                transaction.IsMoneyIn ? TransferDirection.From : TransferDirection.To);
        }

        private static ParsedTransfer? Parse(DiscoveryInternalTransferCandidate transaction)
        {
            return ParseAccountTransfer(transaction) ??
                ParseDebitOrder(transaction) ??
                ParseInterestCashbackAdjustment(transaction) ??
                ParseCreditCardOverduePayment(transaction);
        }

        private static ParsedTransfer? ParseAccountTransfer(DiscoveryInternalTransferCandidate transaction)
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
                TransferKind.AccountTransfer,
                string.Equals(match.Groups["direction"].Value, "from", StringComparison.OrdinalIgnoreCase)
                    ? TransferDirection.From
                    : TransferDirection.To);
        }

        private static ParsedTransfer? ParseInterestCashbackAdjustment(DiscoveryInternalTransferCandidate transaction)
        {
            if (!IsInterestCashbackCategory(transaction.Category))
            {
                return null;
            }

            var descriptionMatch = transaction.IsMoneyIn
                ? InterestCashbackAdjustmentPattern.Match(transaction.Description)
                : InterestCashbackRewardPattern.Match(transaction.Description);
            if (!descriptionMatch.Success)
            {
                return null;
            }

            var accountSuffix = LastFourDigits(transaction.AccountNumber);
            if (accountSuffix == null)
            {
                return null;
            }

            return new ParsedTransfer(
                transaction.Index,
                transaction.AccountNumber,
                accountSuffix,
                descriptionMatch.Groups["rate"].Value,
                transaction.Date,
                Math.Abs(transaction.Amount),
                transaction.IsMoneyIn,
                TransferKind.InterestCashbackAdjustment,
                transaction.IsMoneyIn ? TransferDirection.From : TransferDirection.To);
        }

        private static ParsedTransfer? ParseCreditCardOverduePayment(
            DiscoveryInternalTransferCandidate transaction)
        {
            var accountSuffix = LastFourDigits(transaction.AccountNumber);
            if (accountSuffix == null)
            {
                return null;
            }

            if (transaction.IsMoneyIn && string.Equals(
                    transaction.Description.Trim(),
                    "Payment of overdue amount",
                    StringComparison.OrdinalIgnoreCase))
            {
                return new ParsedTransfer(
                    transaction.Index,
                    transaction.AccountNumber,
                    accountSuffix,
                    null,
                    transaction.Date,
                    Math.Abs(transaction.Amount),
                    true,
                    TransferKind.CreditCardOverduePayment,
                    TransferDirection.To);
            }

            var match = AvailableBalanceTransferPattern.Match(transaction.Description);
            var referencedAccountSuffix = match.Success
                ? LastFourDigits(match.Groups["reference"].Value)
                : null;
            if (transaction.IsMoneyIn || referencedAccountSuffix == null)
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
                false,
                TransferKind.CreditCardOverduePayment,
                TransferDirection.From);
        }

        private static bool DebitOrderReferencesMatch(ParsedTransfer outgoing, ParsedTransfer incoming)
        {
            if (outgoing.ReferencedAccountSuffix == null && incoming.ReferencedAccountSuffix == null)
            {
                return true;
            }

            return
                (outgoing.ReferencedAccountSuffix == null ||
                 outgoing.ReferencedAccountSuffix == incoming.AccountSuffix) &&
                (incoming.ReferencedAccountSuffix == null ||
                 incoming.ReferencedAccountSuffix == incoming.AccountSuffix ||
                 incoming.ReferencedAccountSuffix == outgoing.AccountSuffix);
        }

        private static string? LastFourDigits(string value)
        {
            var digits = new string(value.Where(char.IsDigit).ToArray());
            return digits.Length < 4 ? null : digits[^4..];
        }

        private static string? LastFourDebitOrderReferenceDigits(string value)
        {
            var accountReference = value.Split('-', 2)[0];
            return LastFourDigits(accountReference);
        }

        private static bool IsInterestCashbackCategory(string category)
        {
            return string.Equals(category, "Adjustment", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(category, "Reward", StringComparison.OrdinalIgnoreCase);
        }

        private enum TransferDirection
        {
            To,
            From
        }

        private enum TransferKind
        {
            AccountTransfer,
            DebitOrder,
            InterestCashbackAdjustment,
            CreditCardOverduePayment
        }

        private sealed record ParsedTransfer(
            int Index,
            string AccountNumber,
            string AccountSuffix,
            string? ReferencedAccountSuffix,
            DateTime Date,
            decimal Amount,
            bool IsMoneyIn,
            TransferKind Kind,
            TransferDirection Direction);
    }

    internal sealed record DiscoveryInternalTransferCandidate(
        int Index,
        string AccountNumber,
        DateTime Date,
        string Description,
        decimal Amount,
        bool IsMoneyIn,
        string Category = "");
}
