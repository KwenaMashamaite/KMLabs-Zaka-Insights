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

            PopulateStatementDetails(data, rows.Take(headerIndex).ToList());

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

        private static void PopulateStatementDetails(StatementData data, List<List<PdfWord>> rows)
        {
            var lines = rows
                .Select(row => new StatementLine(row, NormalizeSpaces(string.Join(" ", row.Select(w => w.Text)))))
                .Where(line => !string.IsNullOrWhiteSpace(line.Text))
                .ToList();

            data.AccountType = ExtractAccountType(lines);
            data.AccountNumber = ExtractAccountNumber(lines);
            data.FromDate = ExtractDate(lines, "From Date:");
            data.ToDate = ExtractDate(lines, "To Date:");
            data.PrintDate = ExtractPrintDate(lines);
            data.OpeningBalance = ExtractAmount(lines, "Opening Balance:");
            data.ClosingBalance = ExtractAmount(lines, "Closing Balance:");
            data.AvailableBalance = ExtractOptionalAmount(lines, "Available Balance:") ?? 0m;

            data.Summaries.AddRange(ExtractSummaries(lines));
        }

        private static string ExtractAccountType(List<StatementLine> lines)
        {
            var title = lines.FirstOrDefault(l => l.Text.EndsWith("Statement", StringComparison.OrdinalIgnoreCase))?.Text;

            return string.IsNullOrWhiteSpace(title)
                ? "Unknown"
                : title.Replace("Statement", "", StringComparison.OrdinalIgnoreCase).Trim();
        }

        private static string ExtractAccountNumber(List<StatementLine> lines)
        {
            foreach (var line in lines)
            {
                var match = Regex.Match(line.Text, @"\bAccount\s+(?<account>\d+)\b", RegexOptions.IgnoreCase);
                if (match.Success)
                {
                    return match.Groups["account"].Value;
                }
            }

            throw new InvalidOperationException("Capitec account number not found.");
        }

        private static DateTime ExtractDate(List<StatementLine> lines, string label)
        {
            var line = FindLineContaining(lines, label);
            var match = Regex.Match(line.Text, $@"{Regex.Escape(label)}\s*(?<date>\d{{1,2}}/\d{{1,2}}/\d{{4}})", RegexOptions.IgnoreCase);

            if (!match.Success || !TryParseDate(match.Groups["date"].Value, out var date))
            {
                throw new InvalidOperationException($"Capitec statement date not found for '{label}'.");
            }

            return date;
        }

        private static DateTime ExtractPrintDate(List<StatementLine> lines)
        {
            var line = FindLineContaining(lines, "Print Date:");
            var match = Regex.Match(line.Text, @"Print Date:\s*(?<date>\d{1,2}/\d{1,2}/\d{4})(?:\s+(?<time>\d{1,2}:\d{2}))?", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                throw new InvalidOperationException("Capitec print date not found.");
            }

            var raw = match.Groups["time"].Success
                ? $"{match.Groups["date"].Value} {match.Groups["time"].Value}"
                : match.Groups["date"].Value;

            var formats = new[] { "dd/MM/yyyy HH:mm", "d/M/yyyy H:mm", "dd/MM/yyyy", "d/M/yyyy" };

            if (!DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new InvalidOperationException("Capitec print date is invalid.");
            }

            return date;
        }

        private static decimal ExtractAmount(List<StatementLine> lines, string label)
        {
            return ExtractOptionalAmount(lines, label)
                ?? throw new InvalidOperationException($"Capitec statement amount not found for '{label}'.");
        }

        private static decimal? ExtractOptionalAmount(List<StatementLine> lines, string label)
        {
            var line = lines.FirstOrDefault(l => l.Text.Contains(label, StringComparison.OrdinalIgnoreCase));
            if (line == null)
            {
                return null;
            }

            var start = line.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
            var value = line.Text[(start + label.Length)..];
            var amountMatch = GetAmountMatches(value).Cast<Match>().FirstOrDefault();

            return amountMatch == null ? null : ParseMatchedAmount(amountMatch.Value);
        }

        private static StatementLine FindLineContaining(List<StatementLine> lines, string value)
        {
            return lines.FirstOrDefault(l => l.Text.Contains(value, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Capitec statement field not found: '{value}'.");
        }

        private static List<SummaryGroupData> ExtractSummaries(List<StatementLine> lines)
        {
            var summaries = new List<SummaryGroupData>();

            ExtractTwoColumnSummary(lines, "Money In Summary", "Money Out Summary", summaries);
            ExtractSingleColumnSummary(lines, "Fee Summary", summaries);
            ExtractSingleColumnSummary(lines, "Live Better Benefits Fee Summary", summaries);
            ExtractSingleColumnSummary(lines, "Spending Summary", summaries, totalFromItems: true);

            return summaries
                .GroupBy(s => s.GroupName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }

        private static void ExtractTwoColumnSummary(
            List<StatementLine> lines,
            string leftGroupName,
            string rightGroupName,
            List<SummaryGroupData> summaries)
        {
            var headerIndex = lines.FindIndex(l =>
                l.Text.Contains(leftGroupName, StringComparison.OrdinalIgnoreCase) &&
                l.Text.Contains(rightGroupName, StringComparison.OrdinalIgnoreCase));

            if (headerIndex < 0)
            {
                return;
            }

            var header = lines[headerIndex].Text;
            var rightHeaderStart = header.IndexOf(rightGroupName, StringComparison.OrdinalIgnoreCase);
            var leftHeaderText = header[..rightHeaderStart];
            var rightHeaderText = header[rightHeaderStart..];

            var leftSummary = new SummaryGroupData
            {
                GroupName = leftGroupName,
                Total = ParseSummaryAmount(leftHeaderText) ?? 0m
            };

            var rightSummary = new SummaryGroupData
            {
                GroupName = rightGroupName,
                Total = ParseSummaryAmount(rightHeaderText) ?? 0m
            };

            string? pendingLeftItem = null;
            string? pendingRightItem = null;

            foreach (var line in lines.Skip(headerIndex + 1))
            {
                if (IsSummarySectionBoundary(line.Text))
                {
                    break;
                }

                ProcessSummaryItem(leftSummary, GetColumnText(line, x => x < 290), ref pendingLeftItem);
                ProcessSummaryItem(rightSummary, GetColumnText(line, x => x >= 290), ref pendingRightItem);
            }

            summaries.Add(leftSummary);
            summaries.Add(rightSummary);
        }

        private static void ExtractSingleColumnSummary(
            List<StatementLine> lines,
            string groupName,
            List<SummaryGroupData> summaries,
            bool totalFromItems = false)
        {
            var headerIndex = lines.FindIndex(l => l.Text.Equals(groupName, StringComparison.OrdinalIgnoreCase)
                || l.Text.StartsWith($"{groupName} ", StringComparison.OrdinalIgnoreCase));

            if (headerIndex < 0)
            {
                return;
            }

            var summary = new SummaryGroupData
            {
                GroupName = groupName,
                Total = totalFromItems ? 0m : ParseSummaryAmount(lines[headerIndex].Text) ?? 0m
            };

            string? pendingItem = null;

            foreach (var line in lines.Skip(headerIndex + 1))
            {
                if (IsSummarySectionBoundary(line.Text))
                {
                    break;
                }

                ProcessSummaryItem(summary, line.Text, ref pendingItem);
            }

            if (totalFromItems)
            {
                summary.Total = summary.Items.Sum(i => i.Amount);
            }

            summaries.Add(summary);
        }

        private static bool IsSummarySectionBoundary(string text)
        {
            return text.Contains("Transaction History", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Scheduled Payments", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Spending Summary", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Fee Summary", StringComparison.OrdinalIgnoreCase)
                || text.Contains("24hr Client Care Centre", StringComparison.OrdinalIgnoreCase)
                || text.Contains("Unique Document No.", StringComparison.OrdinalIgnoreCase);
        }

        private static string GetColumnText(StatementLine line, Func<double, bool> includeX)
        {
            return NormalizeSpaces(string.Join(" ",
                line.Words
                    .Where(w => includeX(w.X))
                    .OrderBy(w => w.X)
                    .Select(w => w.Text)));
        }

        private static void ProcessSummaryItem(SummaryGroupData summary, string text, ref string? pendingItem)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            if (!ContainsAmount(text))
            {
                pendingItem = pendingItem == null
                    ? text
                    : $"{pendingItem} {text}";
                return;
            }

            if (pendingItem != null && IsAmountOnly(text))
            {
                text = $"{pendingItem} {text}";
            }

            pendingItem = null;
            AddSummaryItem(summary, text);
        }

        private static void AddSummaryItem(SummaryGroupData summary, string text)
        {
            var amount = ParseSummaryAmount(text);
            if (!amount.HasValue)
            {
                return;
            }

            var amountMatch = GetAmountMatches(text).Cast<Match>().Last();
            var classification = NormalizeSpaces(text.Remove(amountMatch.Index, amountMatch.Length));
            if (string.IsNullOrWhiteSpace(classification))
            {
                return;
            }

            summary.Items.Add(new SummaryItemData
            {
                Classification = classification,
                Amount = amount.Value
            });
        }

        private static bool ContainsAmount(string text)
        {
            return GetAmountMatches(text).Count > 0;
        }

        private static bool IsAmountOnly(string text)
        {
            var matches = GetAmountMatches(text).Cast<Match>().ToList();

            return matches.Count == 1 && matches[0].Value.Trim() == text.Trim();
        }

        private static decimal? ParseSummaryAmount(string text)
        {
            var match = GetAmountMatches(text).Cast<Match>().LastOrDefault();
            return match == null ? null : ParseMatchedAmount(match.Value);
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
                @"-?R?\s?\d[\d,\s]*\.\d{2}-?| -?R?\s?\d[\d,\s]*\.\d{2}",
                RegexOptions.IgnorePatternWhitespace);
        }

        private static decimal? ParseMatchedAmount(string rawValue)
        {
            var normalized = rawValue
                .Replace("R", "")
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

        private static string NormalizeSpaces(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim();
        }

        private sealed class StatementLine
        {
            public StatementLine(List<PdfWord> words, string text)
            {
                Words = words;
                Text = text;
            }

            public List<PdfWord> Words { get; }
            public string Text { get; }
        }
    }
}
