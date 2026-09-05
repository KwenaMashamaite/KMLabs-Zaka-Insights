using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Models.Pdf.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Parser
{
    /// <summary>Parses Discovery statement metadata and document-derived transaction cells.</summary>
    public class DiscoveryPdfParser : IDiscoveryPdfParser
    {
        private static readonly Regex DateRegex = new(@"^\d{1,2} \w{3,9} \d{4}\b", RegexOptions.Compiled);
        private static readonly Regex AmountRegex = new(@"(?<sign>-)?\s?R\s?\d[\d,\s]*\.\d{2}", RegexOptions.Compiled);
        private static readonly Regex AccountSummaryRegex = new(@"^Discovery .+ (?<account>\d{10,})$", RegexOptions.Compiled);
        private static readonly Regex SavingsAccountSummaryRegex = new(@"^Discovery .+ (?<account>\d{8,})$", RegexOptions.Compiled);
        /// <inheritdoc />
        public Statement Parse(DiscoveryPdfExtract extract)
        {
            var lines = extract.Lines;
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

            result.Transactions = extract.Transactions
                .Select(row => ParseTransaction(row, isSavings))
                .ToList();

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

        private static Transaction ParseTransaction(DiscoveryPdfTransactionRow row, bool isSavings)
        {
            var amount = ParseAmount(row.Amount);
            var type = NormalizeSpaces(row.Type);
            var details = NormalizeSpaces(row.Details);

            // Preserve the established names used for matching CSV imports and category overrides.
            if (type.Equals("Debit order", StringComparison.OrdinalIgnoreCase))
            {
                type = "Debit Order";
            }
            else if (!isSavings && type.Equals("RPP", StringComparison.OrdinalIgnoreCase) &&
                (details.Equals("PayShap", StringComparison.OrdinalIgnoreCase) ||
                 details.StartsWith("PayShap ", StringComparison.OrdinalIgnoreCase)))
            {
                type = "RPP PayShap";
                details = details[7..].Trim();
            }

            return new Transaction
            {
                Date = ParseDiscoveryDate(NormalizeSpaces(row.Date)),
                Type = type,
                CardNumberMasked = string.IsNullOrWhiteSpace(row.CardNumberMasked) ? null : row.CardNumberMasked,
                Details = details,
                Amount = Math.Abs(amount),
                IsCredit = amount > 0m
            };
        }

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim();
        }

        private static DateTime ParseDiscoveryDate(string value)
        {
            value = Regex.Replace(value, @"\bSept\b", "Sep", RegexOptions.IgnoreCase);

            // Discovery statement formatting may concatenate the masked card number
            // directly onto the transaction date, e.g. "05 Aug 2026***4382" - Aug 2026 month end statements.
            value = Regex.Replace(value, @"\*{3}\d+$", string.Empty).Trim();

            return DateTime.ParseExact(
                value,
                ["d MMM yyyy", "d MMMM yyyy", "dd MMM yyyy", "dd MMMM yyyy"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None);
        }
    }
}
