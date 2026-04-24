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
            var amounts = ExtractAmounts(row, ranges);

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
                MoneyIn = amounts.TryGetValue("MoneyIn", out var moneyIn) ? moneyIn : null,
                MoneyOut = amounts.TryGetValue("MoneyOut", out var moneyOut) ? moneyOut : null,
                Fee = amounts.TryGetValue("Fee", out var fee) ? fee : null,
                Balance = amounts.TryGetValue("Balance", out var balance) ? balance ?? 0 : 0
            };
        }

        private static Dictionary<string, decimal?> ExtractAmounts(
            List<PdfWord> row,
            Dictionary<string, ColumnRange> ranges)
        {
            var amountColumns = new[] { "MoneyIn", "MoneyOut", "Fee", "Balance" }
                .Where(ranges.ContainsKey)
                .ToDictionary(key => key, key => ranges[key], StringComparer.OrdinalIgnoreCase);

            if (amountColumns.Count == 0)
            {
                return new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);
            }

            var numericRegionStart = amountColumns.Values.Min(c => c.Start) - 10;
            var numericWords = row
                .Where(word => word.X >= numericRegionStart && IsAmountFragment(word.Text))
                .OrderBy(w => w.X)
                .ToList();

            var amountCandidates = GroupAmountCandidates(numericWords);

            var result = new Dictionary<string, decimal?>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in amountCandidates)
            {
                var bestColumn = amountColumns
                    .Select(column => new
                    {
                        Key = column.Key,
                        InRange = item.CenterX >= column.Value.Start && item.CenterX < column.Value.End,
                        Distance = Math.Abs(item.CenterX - column.Value.Anchor)
                    })
                    .OrderByDescending(x => x.InRange)
                    .ThenBy(x => x.Distance)
                    .FirstOrDefault();

                if (bestColumn == null)
                {
                    continue;
                }

                result[bestColumn.Key] = item.Amount;
            }

            return result;
        }

        private static List<(double CenterX, decimal? Amount)> GroupAmountCandidates(List<PdfWord> numericWords)
        {
            const double maxFragmentGap = 8;
            var groups = new List<List<PdfWord>>();

            foreach (var word in numericWords)
            {
                if (groups.Count == 0)
                {
                    groups.Add(new List<PdfWord> { word });
                    continue;
                }

                var currentGroup = groups[^1];
                var previous = currentGroup[^1];
                var gap = word.X - previous.Right;

                if (gap <= maxFragmentGap)
                {
                    currentGroup.Add(word);
                }
                else
                {
                    groups.Add(new List<PdfWord> { word });
                }
            }

            return groups
                .Select(group =>
                {
                    var combinedText = string.Concat(group.Select(w => w.Text));
                    var amount = TryParseAmountToken(combinedText);
                    var centerX = (group[0].X + group[^1].Right) / 2;

                    return (CenterX: centerX, Amount: amount);
                })
                .Where(x => x.Amount.HasValue)
                .ToList();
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

        private static decimal? TryParseAmountToken(string value)
        {
            var matches = GetAmountMatches(value);
            if (matches.Count == 0)
            {
                return null;
            }

            return ParseMatchedAmount(matches[0].Value);
        }

        private static MatchCollection GetAmountMatches(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Regex.Matches(string.Empty, "a^");
            }

            return Regex.Matches(
                value,
                @"-?\d[\d,\s]*\.\d{2}-?| -?\d[\d,\s]*\.\d{2}",
                RegexOptions.IgnorePatternWhitespace);
        }

        private static decimal? ParseMatchedAmount(string rawValue)
        {
            var normalized = rawValue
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

        private static bool IsAmountFragment(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Contains('/'))
            {
                return false;
            }

            return text.Any(char.IsDigit)
                || text.Contains('-')
                || text.Contains('.')
                || text.Contains(',');
        }

        private static string NormalizeHeaderToken(string text)
        {
            return text.Replace("*", "").Trim();
        }
    }
}
