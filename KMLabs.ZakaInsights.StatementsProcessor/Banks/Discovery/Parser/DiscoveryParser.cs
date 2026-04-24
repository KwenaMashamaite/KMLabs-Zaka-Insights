using KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Parser
{
    public class DiscoveryParser
    {
        private static readonly Regex DateRegex = new(@"^\d{1,2} \w{3} \d{4}\b", RegexOptions.Compiled);
        private static readonly Regex AmountRegex = new(@"(?<sign>-)?\s?R\s?\d[\d\s]*\.\d{2}", RegexOptions.Compiled);
        private static readonly Regex AccountSummaryRegex = new(@"^Discovery .+ (?<account>\d{10,})$", RegexOptions.Compiled);
        private static readonly Regex CardNumberRegex = new(@"^\*\*\*\d{4}\s+", RegexOptions.Compiled);

        private static readonly string[] TransactionPrefixes =
        [
            "Declined Dom Card Purch",
            "POS Purchase",
            "Debit Order",
            "Debit order",
            "Group Payment",
            "RPP PayShap",
            "ATM Cash",
            "Transfer",
            "Interest",
            "Reward",
            "Online",
            "EFT",
            "Fee"
        ];

        public ParsedDiscoveryStatement Parse(List<string> lines)
        {
            var result = new ParsedDiscoveryStatement
            {
                AccountNumber = ExtractAccountNumber(lines),
                Name = ExtractName(lines),
                StatementDate = ExtractDate(lines, "Statement date"),
                IsCredit = lines.Any(l => l.Contains("Credit limit"))
            };

            var (from, to) = ExtractPeriod(lines);
            result.PeriodFrom = from;
            result.PeriodTo = to;

            result.OpeningBalance = ExtractAmount(lines, "Opening balance");
            result.ClosingBalance = ExtractAmount(lines, "Closing balance");

            if (result.IsCredit)
            {
                result.CreditLimit = ExtractAmount(lines, "Credit limit");
                result.MinimumDue = ExtractAmount(lines, "Minimum amount due");
                result.FullPaymentDue = ExtractOptionalAmount(lines, "Full payment due");
                result.PaymentDate = ExtractDate(lines, "Payment date");
            }

            result.Transactions = ExtractTransactions(lines);

            return result;
        }

        private string ExtractAccountNumber(List<string> lines)
        {
            foreach (var line in lines)
            {
                var match = AccountSummaryRegex.Match(line);
                if (match.Success)
                {
                    return match.Groups["account"].Value;
                }
            }

            throw new Exception("Discovery account number not found");
        }

        private string ExtractName(List<string> lines)
        {
            return lines.First(l => l.StartsWith("Discovery"))
                .Replace("statement", "", StringComparison.OrdinalIgnoreCase)
                .Trim();
        }

        private DateTime ExtractDate(List<string> lines, string label)
        {
            var line = lines.First(l => l.Contains(label));
            var match = Regex.Match(line, @"\d{1,2} \w{3,9} \d{4}");
            return ParseDiscoveryDate(match.Value);
        }

        private (DateTime, DateTime) ExtractPeriod(List<string> lines)
        {
            var line = lines.First(l => l.Contains("Statement period"));
            var match = Regex.Match(line, @"(\d{1,2} \w{3,9} \d{4}) - (\d{1,2} \w{3,9} \d{4})");

            return (
                ParseDiscoveryDate(match.Groups[1].Value),
                ParseDiscoveryDate(match.Groups[2].Value)
            );
        }

        private decimal ExtractAmount(List<string> lines, string label)
        {
            var line = lines.First(l => l.Contains(label));

            var match = AmountRegex.Match(line);
            if (!match.Success)
                throw new Exception($"Amount not found for '{label}'");

            return ParseAmount(match.Value);
        }

        private decimal ExtractOptionalAmount(List<string> lines, string label)
        {
            var line = lines.FirstOrDefault(l => l.Contains(label));
            if (line == null)
            {
                return 0m;
            }

            var match = AmountRegex.Match(line);
            if (!match.Success)
                throw new Exception($"Amount not found for '{label}'");

            return ParseAmount(match.Value);
        }

        private static decimal ParseAmount(string raw)
        {
            var cleaned = raw
                .Replace("R", "")
                .Replace(" ", "")
                .Replace("\u00A0", "")
                .Trim();

            if (!decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                throw new FormatException($"Invalid amount: '{raw}'");

            return value;
        }

        private List<ParsedTransaction> ExtractTransactions(List<string> lines)
        {
            var transactions = new List<ParsedTransaction>();
            var start = lines.FindIndex(l => l.StartsWith("Date Card"));
            if (start == -1) return transactions;

            var pendingPrefixLines = new List<string>();
            ParsedTransaction? current = null;
            var currentHasLeadingContinuations = false;

            for (var i = start + 1; i < lines.Count; i++)
            {
                var line = lines[i];

                if (IsTransactionTableEnd(line))
                {
                    break;
                }

                if (IsNonTransactionLine(line))
                {
                    continue;
                }

                if (DateRegex.IsMatch(line))
                {
                    if (current != null)
                    {
                        transactions.Add(current);
                    }

                    currentHasLeadingContinuations = pendingPrefixLines.Count > 0;
                    current = ParseTransaction(line, pendingPrefixLines);
                    pendingPrefixLines.Clear();
                    continue;
                }

                if (current == null)
                {
                    pendingPrefixLines.Add(line);
                    continue;
                }

                if (currentHasLeadingContinuations)
                {
                    current.Details = NormalizeSpaces($"{current.Details} {line}");
                    currentHasLeadingContinuations = false;
                }
                else if (ShouldCarryContinuationToNextTransaction(lines, i))
                {
                    pendingPrefixLines.Add(line);
                }
                else
                {
                    current.Details = NormalizeSpaces($"{current.Details} {line}");
                }
            }

            if (current != null)
            {
                transactions.Add(current);
            }

            return transactions;
        }

        private static ParsedTransaction ParseTransaction(string line, List<string> pendingPrefixLines)
        {
            var dateMatch = DateRegex.Match(line);
            var date = ParseDiscoveryDate(dateMatch.Value);

            var amountMatches = AmountRegex.Matches(line);
            if (amountMatches.Count == 0)
                throw new Exception($"Amount not found: {line}");

            var amountMatch = amountMatches[^1];
            var amount = ParseAmount(amountMatch.Value);
            var cardNumberMasked = Regex.Match(line, @"\*\*\*\d{4}").Value;

            var details = line.Remove(amountMatch.Index, amountMatch.Length);
            details = details.Remove(dateMatch.Index, dateMatch.Length).Trim();
            details = details.Replace("!!", "", StringComparison.OrdinalIgnoreCase).Trim();
            details = CardNumberRegex.Replace(details, "");

            if (pendingPrefixLines.Count > 0)
            {
                details = InsertLeadingContinuations(details, pendingPrefixLines);
            }

            details = NormalizeTransactionPrefix(details);
            var type = FindTransactionPrefix(details)
                ?? throw new Exception($"Transaction type not found: {line}");
            details = details[type.Length..].Trim();

            return new ParsedTransaction
            {
                Date = date,
                Type = NormalizeType(type),
                CardNumberMasked = string.IsNullOrWhiteSpace(cardNumberMasked) ? null : cardNumberMasked,
                Details = NormalizeSpaces(details),
                Amount = Math.Abs(amount),
                IsCredit = amount > 0
            };
        }

        private static string InsertLeadingContinuations(string details, List<string> pendingPrefixLines)
        {
            var prefix = FindTransactionPrefix(details);
            var leadingDetails = string.Join(" ", pendingPrefixLines);

            if (prefix == null)
            {
                return $"{details} {leadingDetails}";
            }

            return $"{prefix} {leadingDetails} {details[prefix.Length..].Trim()}";
        }

        private static string NormalizeTransactionPrefix(string details)
        {
            var prefix = FindTransactionPrefix(details);
            if (prefix == null)
            {
                return details;
            }

            var normalizedPrefix = prefix.Equals("Debit order", StringComparison.OrdinalIgnoreCase)
                ? "Debit Order"
                : prefix;

            return $"{normalizedPrefix} {details[prefix.Length..].Trim()}".Trim();
        }

        private static string NormalizeType(string type)
        {
            return type.Equals("Debit order", StringComparison.OrdinalIgnoreCase)
                ? "Debit Order"
                : type;
        }

        private static string? FindTransactionPrefix(string details)
        {
            return TransactionPrefixes.FirstOrDefault(prefix => details.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        private static bool ShouldCarryContinuationToNextTransaction(List<string> lines, int currentIndex)
        {
            for (var i = currentIndex + 1; i < lines.Count; i++)
            {
                var line = lines[i];

                if (IsTransactionTableEnd(line))
                {
                    return false;
                }

                if (IsNonTransactionLine(line))
                {
                    continue;
                }

                if (!DateRegex.IsMatch(line))
                {
                    continue;
                }

                return HasOnlyTransactionPrefix(line);
            }

            return false;
        }

        private static bool HasOnlyTransactionPrefix(string line)
        {
            var dateMatch = DateRegex.Match(line);
            var amountMatches = AmountRegex.Matches(line);
            if (amountMatches.Count == 0)
            {
                return false;
            }

            var amountMatch = amountMatches[^1];
            var details = line.Remove(amountMatch.Index, amountMatch.Length);
            details = details.Remove(dateMatch.Index, dateMatch.Length).Trim();
            details = CardNumberRegex.Replace(details, "");
            details = details.Replace("!!", "", StringComparison.OrdinalIgnoreCase).Trim();
            details = NormalizeTransactionPrefix(details);

            return details is "POS Purchase" or "ATM Cash" or "Transfer" or "Fee";
        }

        private static bool IsTransactionTableEnd(string line)
        {
            return line.StartsWith("Closing balance", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total VAT", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("***")
                || line.StartsWith("!! =")
                || line.StartsWith("Your interest rate", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("To qualify", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNonTransactionLine(string line)
        {
            return line.StartsWith("Opening balance", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Full payment due", StringComparison.OrdinalIgnoreCase)
                || line.Equals("Straight Budget", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Date Card", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Discovery Bank Limited", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Discovery Place", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("1 Discovery Place", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("FSP number", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim();
        }

        private static DateTime ParseDiscoveryDate(string value)
        {
            return DateTime.ParseExact(
                value,
                ["d MMM yyyy", "d MMMM yyyy", "dd MMM yyyy", "dd MMMM yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
        }
    }
}
