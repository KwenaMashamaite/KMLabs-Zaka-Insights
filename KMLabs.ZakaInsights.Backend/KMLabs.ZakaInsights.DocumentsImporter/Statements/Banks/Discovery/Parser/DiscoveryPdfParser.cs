using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    public class DiscoveryPdfParser : IDiscoveryPdfParser
    {
        private static readonly Regex DateRegex = new(@"^\d{1,2} \w{3,9} \d{4}\b", RegexOptions.Compiled);
        private static readonly Regex AmountRegex = new(@"(?<sign>-)?\s?R\s?\d[\d\s]*\.\d{2}", RegexOptions.Compiled);
        private static readonly Regex AccountSummaryRegex = new(@"^Discovery .+ (?<account>\d{10,})$", RegexOptions.Compiled);
        private static readonly Regex SavingsAccountSummaryRegex = new(@"^Discovery .+ (?<account>\d{8,})$", RegexOptions.Compiled);
        private static readonly Regex CardNumberRegex = new(@"^\*\*\*\d{4}\s+", RegexOptions.Compiled);

        private static readonly string[] TransactionPrefixes =
        [
            "POS Withdrawal",
            "POS Purchase",
            "Purchase",
            "Debit Order",
            "Debit order",
            "Group Payment",
            "RPP PayShap",
            "RPP",
            "ATM Cash",
            "Transfer",
            "Interest",
            "Reward",
            "Online",
            "EFT",
            "Fee",
            "Adjustment"
        ];

        public Statement Parse(List<string> lines)
        {
            var isSavings = IsSavingsStatement(lines);
            var result = new Statement
            {
                AccountNumber = ExtractAccountNumber(lines, isSavings),
                Name = ExtractName(lines, isSavings),
                StatementDate = ExtractDate(lines, "Statement date"),
                IsCredit = lines.Any(l => l.Contains("Credit limit", StringComparison.OrdinalIgnoreCase)),
                IsSavingsAccount = isSavings
            };

            var (from, to) = ExtractPeriod(lines);
            result.PeriodFrom = from;
            result.PeriodTo = to;

            result.OpeningBalance = isSavings
                ? ExtractAmount(lines, "Opening balance", "Opening Balance", "Balance brought forward")
                : ExtractAmount(lines, "Opening balance");

            result.ClosingBalance = isSavings
                ? ExtractAmount(lines, "Closing balance", "Closing Balance", "Current balance", "Available balance")
                : ExtractAmount(lines, "Closing balance");

            if (result.IsCredit)
            {
                result.CreditLimit = ExtractAmount(lines, "Credit limit");
                result.MinimumDue = ExtractAmount(lines, "Minimum amount due");
                result.FullPaymentDue = ExtractOptionalAmount(lines, "Full payment due");
                result.PaymentDate = ExtractDate(lines, "Payment date");
            }
            else if (result.IsSavingsAccount)
            {
                result.NoticePeriodDays = ExtractNoticePeriodDays(lines);
                result.CreditInterestRatePercent = ExtractCreditInterestRatePercent(lines);
            }

            result.Transactions = ExtractTransactions(lines, isSavings);

            return result;
        }

        private string ExtractAccountNumber(List<string> lines, bool isSavings)
        {
            var regex = isSavings ? SavingsAccountSummaryRegex : AccountSummaryRegex;

            foreach (var line in lines)
            {
                var match = regex.Match(line);
                if (match.Success)
                {
                    return match.Groups["account"].Value;
                }
            }

            throw new Exception("Discovery account number not found");
        }

        private static bool IsSavingsStatement(List<string> lines)
        {
            return lines.Any(l =>
                l.Contains("savings", StringComparison.OrdinalIgnoreCase)
                || l.Contains("notice account", StringComparison.OrdinalIgnoreCase)
                || l.Contains("demand account", StringComparison.OrdinalIgnoreCase));
        }

        private string ExtractName(List<string> lines, bool isSavings)
        {
            if (!isSavings)
            {
                return lines.First(l => l.StartsWith("Discovery"))
                    .Replace("statement", "", StringComparison.OrdinalIgnoreCase)
                    .Trim();
            }

            var line = lines.FirstOrDefault(l =>
                    l.StartsWith("Discovery", StringComparison.OrdinalIgnoreCase)
                    && l.EndsWith("statement", StringComparison.OrdinalIgnoreCase))
                ?? lines.First(l => l.StartsWith("Discovery", StringComparison.OrdinalIgnoreCase));

            return line
                .Replace("statement", "", StringComparison.OrdinalIgnoreCase)
                .Trim();
        }

        private DateTime ExtractDate(List<string> lines, string label)
        {
            var line = lines.First(l => l.Contains(label, StringComparison.OrdinalIgnoreCase));
            var match = Regex.Match(line, @"\d{1,2} \w{3,9} \d{4}");
            return ParseDiscoveryDate(match.Value);
        }

        private (DateTime, DateTime) ExtractPeriod(List<string> lines)
        {
            var line = lines.First(l => l.Contains("Statement period", StringComparison.OrdinalIgnoreCase));
            var match = Regex.Match(line, @"(\d{1,2} \w{3,9} \d{4}) - (\d{1,2} \w{3,9} \d{4})");

            return (
                ParseDiscoveryDate(match.Groups[1].Value),
                ParseDiscoveryDate(match.Groups[2].Value)
            );
        }

        private decimal ExtractAmount(List<string> lines, params string[] labels)
        {
            var line = lines.First(l => labels.Any(label => l.Contains(label, StringComparison.OrdinalIgnoreCase)));

            var match = AmountRegex.Match(line);
            if (!match.Success)
                throw new Exception($"Amount not found for '{labels[0]}'");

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

        private static int? ExtractNoticePeriodDays(List<string> lines)
        {
            var line = lines.FirstOrDefault(l => l.StartsWith("Notice period", StringComparison.OrdinalIgnoreCase));
            if (line == null)
            {
                return null;
            }

            var match = Regex.Match(line, @"Notice period\s+(?<days>\d+)\s+Days", RegexOptions.IgnoreCase);

            return match.Success && int.TryParse(match.Groups["days"].Value, out var days)
                ? days
                : null;
        }

        private static decimal? ExtractCreditInterestRatePercent(List<string> lines)
        {
            foreach (var line in lines)
            {
                var match = Regex.Match(line, @"\+\s*(?<rate>\d+(?:\.\d+)?)%", RegexOptions.IgnoreCase);
                if (match.Success &&
                    decimal.TryParse(match.Groups["rate"].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var rate))
                {
                    return rate;
                }
            }

            return null;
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

        private List<Transaction> ExtractTransactions(List<string> lines, bool isSavings)
        {
            var transactions = new List<Transaction>();
            var start = isSavings
                ? lines.FindIndex(IsSavingsTransactionHeader)
                : lines.FindIndex(l => l.StartsWith("Date Card"));
            if (start == -1) return transactions;

            var pendingPrefixLines = new List<string>();
            var pendingTypeLines = new List<string>();
            Transaction? current = null;
            var currentHasLeadingContinuations = false;

            for (var i = start + 1; i < lines.Count; i++)
            {
                var line = lines[i];

                if (IsTransactionTableEnd(line, isSavings))
                {
                    break;
                }

                if (IsNonTransactionLine(line, isSavings))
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
                    current = isSavings
                        ? ParseSavingsTransaction(line, pendingPrefixLines)
                        : ParseTransaction(line, pendingPrefixLines, pendingTypeLines);
                    pendingPrefixLines.Clear();
                    pendingTypeLines.Clear();
                    continue;
                }

                if (!isSavings && ShouldCarryTypeFragmentToNextTransaction(lines, i))
                {
                    pendingTypeLines.Add(line);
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
                else if (TryApplyWrappedTransactionType(current, line))
                {
                    continue;
                }
                else if (ShouldCarryContinuationToNextTransaction(lines, i, isSavings))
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

        private static bool TryApplyWrappedTransactionType(Transaction transaction, string line)
        {
            if (!line.Equals("Withdrawal", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (transaction.Type.Equals("POS", StringComparison.OrdinalIgnoreCase))
            {
                transaction.Type = "POS Withdrawal";
                return true;
            }

            if (!string.IsNullOrWhiteSpace(transaction.Type) ||
                !TryRemoveLeadingTypeFragment(transaction.Details, "POS", out var details))
            {
                return false;
            }

            transaction.Type = "POS Withdrawal";
            transaction.Details = details;

            return true;
        }

        private static bool TryRemoveLeadingTypeFragment(string value, string fragment, out string remaining)
        {
            remaining = string.Empty;
            if (!value.StartsWith(fragment, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (value.Length > fragment.Length && !char.IsWhiteSpace(value[fragment.Length]))
            {
                return false;
            }

            remaining = NormalizeSpaces(value[fragment.Length..]);
            return true;
        }

        private static Transaction ParseTransaction(
            string line,
            List<string> pendingPrefixLines,
            List<string> pendingTypeLines)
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
            var type = FindTransactionPrefix(details);
            if (type != null)
            {
                details = details[type.Length..].Trim();
            }
            else if (pendingTypeLines.Count > 0)
            {
                type = string.Join(" ", pendingTypeLines);
            }

            return new Transaction
            {
                Date = date,
                Type = type == null ? string.Empty : NormalizeType(type),
                CardNumberMasked = string.IsNullOrWhiteSpace(cardNumberMasked) ? null : cardNumberMasked,
                Details = NormalizeSpaces(details),
                Amount = Math.Abs(amount),
                IsCredit = amount > 0
            };
        }

        private static Transaction ParseSavingsTransaction(string line, List<string> pendingPrefixLines)
        {
            var dateMatch = DateRegex.Match(line);
            var date = ParseDiscoveryDate(dateMatch.Value);

            var amountMatches = AmountRegex.Matches(line);
            if (amountMatches.Count == 0)
                throw new Exception($"Amount not found: {line}");

            var amountMatch = amountMatches[^1];
            var amount = ParseAmount(amountMatch.Value);

            var text = line.Remove(amountMatch.Index, amountMatch.Length);
            text = text.Remove(dateMatch.Index, dateMatch.Length).Trim();
            text = NormalizeSpaces(text);

            var parts = text.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
                throw new Exception($"Savings transaction type not found: {line}");

            var type = parts[0];
            var details = parts.Length > 1 ? parts[1] : string.Empty;

            if (pendingPrefixLines.Count > 0)
            {
                details = NormalizeSpaces($"{string.Join(" ", pendingPrefixLines)} {details}");
            }

            return new Transaction
            {
                Date = date,
                Type = type,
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

        private static bool ShouldCarryTypeFragmentToNextTransaction(List<string> lines, int currentIndex)
        {
            var line = lines[currentIndex];
            if (!line.Equals("POS", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            for (var i = currentIndex + 1; i < lines.Count; i++)
            {
                var nextLine = lines[i];

                if (IsTransactionTableEnd(nextLine))
                {
                    return false;
                }

                if (IsNonTransactionLine(nextLine))
                {
                    continue;
                }

                if (!DateRegex.IsMatch(nextLine))
                {
                    continue;
                }

                return FindTransactionPrefix(ExtractTransactionText(nextLine)) == null;
            }

            return false;
        }

        private static string ExtractTransactionText(string line)
        {
            var dateMatch = DateRegex.Match(line);
            var amountMatches = AmountRegex.Matches(line);
            if (amountMatches.Count == 0)
            {
                return string.Empty;
            }

            var amountMatch = amountMatches[^1];
            var details = line.Remove(amountMatch.Index, amountMatch.Length);
            details = details.Remove(dateMatch.Index, dateMatch.Length).Trim();
            details = details.Replace("!!", "", StringComparison.OrdinalIgnoreCase).Trim();
            details = CardNumberRegex.Replace(details, "");

            return NormalizeTransactionPrefix(details);
        }

        private static bool ShouldCarryContinuationToNextTransaction(List<string> lines, int currentIndex, bool isSavings)
        {
            for (var i = currentIndex + 1; i < lines.Count; i++)
            {
                var line = lines[i];

                if (IsTransactionTableEnd(line, isSavings))
                {
                    return false;
                }

                if (IsNonTransactionLine(line, isSavings))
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

            return details is "POS Purchase" or "Purchase" or "ATM Cash" or "Transfer" or "Fee";
        }

        private static bool IsTransactionTableEnd(string line, bool isSavings = false)
        {
            return line.StartsWith("Closing balance", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Total VAT", StringComparison.OrdinalIgnoreCase)
                || (isSavings && line.StartsWith("Total credits", StringComparison.OrdinalIgnoreCase))
                || (isSavings && line.StartsWith("Total debits", StringComparison.OrdinalIgnoreCase))
                || (isSavings && line.StartsWith("Important information", StringComparison.OrdinalIgnoreCase))
                || line.StartsWith("***")
                || line.StartsWith("!! =")
                || line.StartsWith("Your interest rate", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("To qualify", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNonTransactionLine(string line, bool isSavings = false)
        {
            return line.StartsWith("Opening balance", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Full payment due", StringComparison.OrdinalIgnoreCase)
                || line.Equals("Straight Budget", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Date Card", StringComparison.OrdinalIgnoreCase)
                || (isSavings && IsSavingsTransactionHeader(line))
                || line.StartsWith("Discovery Bank Limited", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("Discovery Place", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("1 Discovery Place", StringComparison.OrdinalIgnoreCase)
                || line.StartsWith("FSP number", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSavingsTransactionHeader(string line)
        {
            return line.StartsWith("Date", StringComparison.OrdinalIgnoreCase)
                && (line.Contains("Details", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Description", StringComparison.OrdinalIgnoreCase))
                && (line.Contains("Amount", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Balance", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Money", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Debit", StringComparison.OrdinalIgnoreCase)
                    || line.Contains("Credit", StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim();
        }

        private static DateTime ParseDiscoveryDate(string value)
        {
            value = Regex.Replace(value, @"\bSept\b", "Sep", RegexOptions.IgnoreCase);

            return DateTime.ParseExact(
                value,
                ["d MMM yyyy", "d MMMM yyyy", "dd MMM yyyy", "dd MMMM yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
        }
    }
}
