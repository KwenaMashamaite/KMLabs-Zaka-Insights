using KMLabs.ZakaInsights.StatementsImporter.Core.Models;
using KMLabs.ZakaInsights.StatementsImporter.Core.Processing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Capitec.Parser
{
    public class CapitecPdfParser
    {
        public StatementData Parse(List<List<PdfWord>> rows)
        {
            var data = new StatementData();

            var headerIndex = FindHeaderIndex(rows);
            if (headerIndex < 0)
            {
                return data;
            }

            var headerRows = GetHeaderRows(rows, headerIndex);
            var ranges = ColumnDetector.Detect(headerRows);
            var transactionRows = rows.Skip(headerIndex + headerRows.Count).ToList();
            var stitchedRows = RowStitcher.Stitch(transactionRows);

            foreach (var row in stitchedRows)
            {
                var transaction = ParseRow(row, ranges);
                if (transaction == null)
                {
                    continue;
                }

                data.Transactions.Add(transaction);
            }

            return data;
        }

        private static int FindHeaderIndex(List<List<PdfWord>> rows)
        {
            return rows.FindIndex(row =>
            {
                var tokens = row.Select(w => NormalizeHeaderToken(w.Text)).ToList();

                return tokens.Contains("Date")
                    && tokens.Contains("Description")
                    && (tokens.Contains("Category")
                        || tokens.Contains("Balance")
                        || tokens.Contains("Money"));
            });
        }

        private static List<List<PdfWord>> GetHeaderRows(List<List<PdfWord>> rows, int headerIndex)
        {
            var headerRows = new List<List<PdfWord>> { rows[headerIndex] };

            if (headerIndex + 1 < rows.Count)
            {
                var nextRow = rows[headerIndex + 1];
                var nextRowText = string.Join(" ", nextRow.Select(w => w.Text));
                var nextTokens = nextRow
                    .Select(w => NormalizeHeaderToken(w.Text))
                    .Where(t => !string.IsNullOrWhiteSpace(t))
                    .ToList();
                var looksLikeSecondHeaderRow = !nextTokens.Any(t => t.Contains('/'))
                    && nextTokens.All(t => t is "In" or "Out" or "Fee" or "Fee*");

                if (looksLikeSecondHeaderRow)
                {
                    headerRows.Add(nextRow);
                }
            }

            return headerRows;
        }

        private TransactionData? ParseRow(List<PdfWord> row, Dictionary<string, ColumnRange> ranges)
        {
            string Get(string key)
            {
                if (!ranges.TryGetValue(key, out var range))
                {
                    return string.Empty;
                }

                return string.Join(" ",
                    row.Where(w => w.X >= range.Start && w.X < range.End)
                        .OrderByDescending(w => w.Y)
                        .ThenBy(w => w.X)
                        .Select(w => w.Text));
            }

            if (!TryParseDate(Get("Date"), out var date))
            {
                return null;
            }

            return new TransactionData
            {
                Date = date,
                Description = Get("Description"),
                Classification = Get("Category"),
                MoneyIn = ParseAmount(Get("MoneyIn")),
                MoneyOut = ParseAmount(Get("MoneyOut")),
                Fee = ParseAmount(Get("Fee")),
                Balance = ParseAmount(Get("Balance")) ?? 0
            };
        }

        private static bool TryParseDate(string value, out DateTime date)
        {
            var formats = new[]
            {
                "dd/MM/yyyy",
                "d/M/yyyy",
                "dd-MM-yyyy",
                "d-M-yyyy"
            };

            return DateTime.TryParseExact(
                value.Trim(),
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private static decimal? ParseAmount(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var matches = Regex.Matches(
                value,
                @"-?\d[\d,\s]*\.\d{2}-?| -?\d[\d,\s]*\.\d{2}",
                RegexOptions.IgnorePatternWhitespace);

            if (matches.Count == 0)
            {
                return null;
            }

            var normalized = matches[^1].Value
                .Replace(",", "")
                .Replace(" ", "")
                .Trim();

            if (normalized.EndsWith("-", StringComparison.Ordinal))
            {
                normalized = $"-{normalized[..^1]}";
            }

            return decimal.TryParse(
                normalized,
                NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture,
                out var amount)
                ? amount
                : null;
        }

        private static string NormalizeHeaderToken(string text)
        {
            return text.Replace("*", "").Trim();
        }
    }
}
