using System.Globalization;
using System.Text.RegularExpressions;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Parser
{
    /// <summary>
    /// Parses Sage payslip rows into a payslip import model.
    /// </summary>
    internal sealed class SagePaySlipParser : ISagePaySlipParser
    {
        private const string TotalPackageName = "Total Package";
        private const string CashName = "Cash";

        private static readonly Regex PayDateRegex = new(@"PAY DATE:\s*(?<date>\d{2}/\d{2}/\d{4})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TotalEarningsRegex = new(@"TOTAL EARNINGS\s+(?<amount>\d[\d\s]*\.\d{2})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex TotalDeductionsRegex = new(@"TOTAL DEDUCTIONS\s+(?<amount>\d[\d\s]*\.\d{2})", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex NettPayRegex = new(@"NETT PAY\s+(?<amount>\d[\d\s]*\.\d{2})", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <inheritdoc />
        public PaySlipImport Parse(IReadOnlyList<SagePaySlipRow> rows)
        {
            ValidateOfficialSagePaySlip(rows);

            var payDate = ExtractPayDate(rows);
            var sectionRows = ExtractPaySectionRows(rows);

            var costToCompanyItems = new List<PaySlipImportItem>();
            var earnings = new List<PaySlipImportItem>();
            var deductions = new List<PaySlipImportItem>();
            decimal? costToCompany = null;

            foreach (var row in sectionRows)
            {
                AddCostToCompanyItem(costToCompanyItems, row.CostToCompanyDescription, row.CostToCompanyAmount, ref costToCompany);
                AddItem(earnings, row.EarningDescription, row.EarningAmount);
                AddItem(deductions, row.DeductionDescription, row.DeductionAmount);
            }

            return new PaySlipImport(
                GetSalaryMonth(payDate),
                costToCompany ?? throw new InvalidOperationException("Sage payslip total package not found."),
                costToCompanyItems,
                earnings,
                deductions,
                ExtractRequiredAmount(rows, TotalEarningsRegex, "gross pay"),
                ExtractRequiredAmount(rows, TotalDeductionsRegex, "total deductions"),
                ExtractRequiredAmount(rows, NettPayRegex, "nett pay"));
        }

        private static void ValidateOfficialSagePaySlip(IReadOnlyList<SagePaySlipRow> rows)
        {
            var text = string.Join(" ", rows.Select(row => row.Text));
            var hasPayDate = rows.Any(row => PayDateRegex.IsMatch(row.Text));
            var hasPaySection = rows.Any(row =>
                row.Text.Contains("ADDITIONAL INFO", StringComparison.OrdinalIgnoreCase) &&
                row.Text.Contains("EARNINGS", StringComparison.OrdinalIgnoreCase) &&
                row.Text.Contains("DEDUCTIONS", StringComparison.OrdinalIgnoreCase));
            var hasTotals = ContainsAll(text, "TOTAL EARNINGS", "TOTAL DEDUCTIONS", "NETT PAY");
            var hasYearToDateTotals = text.Contains("YEAR TO DATE TOTALS", StringComparison.OrdinalIgnoreCase);
            var hasCostToCompanySummary = text.Contains(TotalPackageName, StringComparison.OrdinalIgnoreCase);

            if (!hasPayDate || !hasPaySection || !hasTotals || !hasYearToDateTotals || !hasCostToCompanySummary)
            {
                throw new StatementImportValidationException("The uploaded PDF does not match the expected official Sage payslip format.");
            }
        }

        private static DateTime GetSalaryMonth(DateTime payDate)
        {
            return DateTime.SpecifyKind(new DateTime(payDate.Year, payDate.Month, 1), DateTimeKind.Utc);
        }

        private static DateTime ExtractPayDate(IEnumerable<SagePaySlipRow> rows)
        {
            foreach (var row in rows)
            {
                var match = PayDateRegex.Match(row.Text);
                if (match.Success)
                {
                    return DateTime.SpecifyKind(
                        DateTime.ParseExact(match.Groups["date"].Value, "dd/MM/yyyy", CultureInfo.InvariantCulture),
                        DateTimeKind.Utc);
                }
            }

            throw new InvalidOperationException("Sage payslip pay date not found.");
        }

        private static IReadOnlyList<SagePaySlipRow> ExtractPaySectionRows(IReadOnlyList<SagePaySlipRow> rows)
        {
            var start = rows.ToList().FindIndex(row =>
                row.Text.Contains("ADDITIONAL INFO", StringComparison.OrdinalIgnoreCase) &&
                row.Text.Contains("EARNINGS", StringComparison.OrdinalIgnoreCase) &&
                row.Text.Contains("DEDUCTIONS", StringComparison.OrdinalIgnoreCase));

            if (start == -1)
            {
                throw new InvalidOperationException("Sage payslip pay section not found.");
            }

            return rows
                .Skip(start + 1)
                .TakeWhile(row => !row.Text.StartsWith("YEAR TO DATE TOTALS", StringComparison.OrdinalIgnoreCase))
                .Where(row =>
                    HasAmount(row.CostToCompanyAmount) ||
                    HasAmount(row.EarningAmount) ||
                    HasAmount(row.DeductionAmount))
                .ToList();
        }

        private static void AddItem(ICollection<PaySlipImportItem> items, string? description, string? amount)
        {
            if (string.IsNullOrWhiteSpace(description) || !TryParseAmount(amount, out var parsedAmount))
            {
                return;
            }

            items.Add(new PaySlipImportItem(NormalizeDescription(description), parsedAmount));
        }

        private static void AddCostToCompanyItem(
            ICollection<PaySlipImportItem> items,
            string? description,
            string? amount,
            ref decimal? costToCompany)
        {
            if (string.IsNullOrWhiteSpace(description) || !TryParseAmount(amount, out var parsedAmount))
            {
                return;
            }

            var name = NormalizeDescription(description);
            if (name.Equals(TotalPackageName, StringComparison.OrdinalIgnoreCase))
            {
                costToCompany = parsedAmount;
                return;
            }

            if (IsPackageCashName(name))
            {
                return;
            }

            items.Add(new PaySlipImportItem(name, parsedAmount));
        }

        private static decimal ExtractRequiredAmount(IEnumerable<SagePaySlipRow> rows, Regex regex, string label)
        {
            foreach (var row in rows)
            {
                var match = regex.Match(row.Text);
                if (match.Success && TryParseAmount(match.Groups["amount"].Value, out var amount))
                {
                    return amount;
                }
            }

            throw new InvalidOperationException($"Sage payslip {label} not found.");
        }

        private static bool HasAmount(string? value)
        {
            return TryParseAmount(value, out _);
        }

        private static bool TryParseAmount(string? value, out decimal amount)
        {
            amount = 0m;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Replace(" ", string.Empty, StringComparison.OrdinalIgnoreCase);
            return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);
        }

        private static string NormalizeDescription(string value)
        {
            return Regex.Replace(value.Replace("-", " ", StringComparison.OrdinalIgnoreCase), @"\s+", " ").Trim();
        }

        private static bool IsPackageCashName(string value)
        {
            var normalized = value.TrimStart('=', ' ');
            return normalized.Equals(CashName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsAll(string value, params string[] expectedValues)
        {
            return expectedValues.All(expected => value.Contains(expected, StringComparison.OrdinalIgnoreCase));
        }
    }
}
