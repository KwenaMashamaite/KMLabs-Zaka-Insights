using KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Models.Pdf;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Processing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Parser
{
    public class CapitecPdfParser : ICapitecPdfParser
    {
        public Statement Parse(List<List<PdfWord>> rows)
        {
            var data = new Statement();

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

        private static void PopulateStatementDetails(Statement data, List<List<PdfWord>> rows)
        {
            var lines = rows
                .Select(row => new StatementLine(row, NormalizeSpaces(string.Join(" ", row.Select(w => w.Text)))))
                .Where(line => !string.IsNullOrWhiteSpace(line.Text))
                .ToList();

            data.AccountType = ExtractAccountType(lines);
            data.AccountName = ExtractAccountName(lines, data.AccountType);
            data.AccountNumber = ExtractAccountNumber(lines);
            data.FromDate = ExtractFromDate(lines);
            data.ToDate = ExtractToDate(lines);
            data.PrintDate = ExtractPrintDate(lines);
            data.OpeningBalance = ExtractAmount(lines, "Opening Balance:", "Previous Balance:", "Balance Brought Forward:");
            data.ClosingBalance = ExtractAmount(lines, "Closing Balance:", "Current Balance:", "Total Outstanding:", "Total Amount Due:");
            data.AvailableBalance = ExtractOptionalAmount(lines, "Available Balance:", "Available Credit:", "Available Funds:") ?? 0m;

            data.Summaries.AddRange(ExtractSummaries(lines));
        }

        private static string ExtractAccountType(List<StatementLine> lines)
        {
            var title = lines.FirstOrDefault(l => l.Text.EndsWith("Statement", StringComparison.OrdinalIgnoreCase))?.Text;

            if (!string.IsNullOrWhiteSpace(title))
            {
                return title.Replace("Statement", "", StringComparison.OrdinalIgnoreCase).Trim();
            }

            if (lines.Any(l => l.Text.Contains("Credit Card", StringComparison.OrdinalIgnoreCase)))
            {
                return "Credit Card";
            }

            if (lines.Any(l => l.Text.Contains("Credit Account", StringComparison.OrdinalIgnoreCase)))
            {
                return "Credit Account";
            }

            return "Unknown";
        }

        private static string ExtractAccountName(List<StatementLine> lines, string accountType)
        {
            var labels = new[] { "Account Name:", "Account Holder:", "Client Name:", "Name:" };

            foreach (var label in labels)
            {
                var line = lines.FirstOrDefault(l => l.Text.Contains(label, StringComparison.OrdinalIgnoreCase));
                if (line == null)
                {
                    continue;
                }

                var start = line.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
                var value = line.Text[(start + label.Length)..].Trim();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            var statementTitle = lines.FirstOrDefault(l =>
                l.Text.EndsWith("Statement", StringComparison.OrdinalIgnoreCase) ||
                l.Text.Contains("Transaction History", StringComparison.OrdinalIgnoreCase))?.Text;

            return string.IsNullOrWhiteSpace(statementTitle)
                ? accountType
                : statementTitle;
        }

        private static string ExtractAccountNumber(List<StatementLine> lines)
        {
            foreach (var line in lines)
            {
                var match = Regex.Match(
                    line.Text,
                    @"\b(?:Account|Account\s+Number|Account\s+No\.?|Credit\s+Card\s+Account)\s*:?\s*(?<account>\d+)\b",
                    RegexOptions.IgnoreCase);

                if (match.Success)
                {
                    return match.Groups["account"].Value;
                }
            }

            throw new InvalidOperationException("Capitec account number not found.");
        }

        private static DateTime ExtractFromDate(List<StatementLine> lines)
        {
            return ExtractDate(lines, "From Date:", "Start Date:", "Period From:", "Statement From:")
                ?? ExtractDateRange(lines)?.FromDate
                ?? throw new InvalidOperationException("Capitec statement from date not found.");
        }

        private static DateTime ExtractToDate(List<StatementLine> lines)
        {
            return ExtractDate(lines, "To Date:", "End Date:", "Period To:", "Statement To:")
                ?? ExtractDateRange(lines)?.ToDate
                ?? throw new InvalidOperationException("Capitec statement to date not found.");
        }

        private static DateTime? ExtractDate(List<StatementLine> lines, params string[] labels)
        {
            foreach (var label in labels)
            {
                var line = lines.FirstOrDefault(l => l.Text.Contains(label, StringComparison.OrdinalIgnoreCase));
                if (line == null)
                {
                    continue;
                }

                var start = line.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
                var value = line.Text[(start + label.Length)..];
                var dateMatch = GetDateMatches(value).Cast<Match>().FirstOrDefault();

                if (dateMatch != null && TryParseDate(dateMatch.Value, out var date))
                {
                    return date;
                }
            }

            return null;
        }

        private static DateTime ExtractPrintDate(List<StatementLine> lines)
        {
            var labels = new[] { "Print Date:", "Date Printed:", "Generated Date:", "Statement Date:" };

            foreach (var label in labels)
            {
                var line = lines.FirstOrDefault(l => l.Text.Contains(label, StringComparison.OrdinalIgnoreCase));
                if (line == null)
                {
                    continue;
                }

                var start = line.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
                var value = line.Text[(start + label.Length)..];
                var match = Regex.Match(
                    value,
                    @"(?<date>\d{1,2}[/-]\d{1,2}[/-]\d{4}|\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4})(?:\s+(?<time>\d{1,2}:\d{2}))?",
                    RegexOptions.IgnoreCase);

                if (!match.Success)
                {
                    continue;
                }

                var raw = match.Groups["time"].Success
                    ? $"{match.Groups["date"].Value} {match.Groups["time"].Value}"
                    : match.Groups["date"].Value;

                if (TryParseDate(raw, out var date))
                {
                    return date;
                }
            }

            return ExtractDateRange(lines)?.ToDate
                ?? throw new InvalidOperationException("Capitec print date not found.");
        }

        private static decimal ExtractAmount(List<StatementLine> lines, params string[] labels)
        {
            return ExtractOptionalAmount(lines, labels)
                ?? throw new InvalidOperationException($"Capitec statement amount not found for '{labels[0]}'.");
        }

        private static decimal? ExtractOptionalAmount(List<StatementLine> lines, params string[] labels)
        {
            foreach (var label in labels)
            {
                var line = lines.FirstOrDefault(l => l.Text.Contains(label, StringComparison.OrdinalIgnoreCase));
                if (line == null)
                {
                    continue;
                }

                var start = line.Text.IndexOf(label, StringComparison.OrdinalIgnoreCase);
                var value = line.Text[(start + label.Length)..];
                var amountMatch = GetAmountMatches(value).Cast<Match>().FirstOrDefault();

                if (amountMatch != null)
                {
                    return ParseMatchedAmount(amountMatch.Value);
                }
            }

            return null;
        }

        private static StatementDateRange? ExtractDateRange(List<StatementLine> lines)
        {
            foreach (var line in lines)
            {
                if (!line.Text.Contains("statement", StringComparison.OrdinalIgnoreCase)
                    && !line.Text.Contains("period", StringComparison.OrdinalIgnoreCase)
                    && !line.Text.Contains("date range", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var dates = GetDateMatches(line.Text)
                    .Cast<Match>()
                    .Select(m => m.Value)
                    .Where(d => TryParseDate(d, out _))
                    .ToList();

                if (dates.Count >= 2
                    && TryParseDate(dates[0], out var fromDate)
                    && TryParseDate(dates[1], out var toDate))
                {
                    return new StatementDateRange(fromDate, toDate);
                }
            }

            return null;
        }

        private static List<SummaryGroup> ExtractSummaries(List<StatementLine> lines)
        {
            var summaries = new List<SummaryGroup>();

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
            List<SummaryGroup> summaries)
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

            var leftSummary = new SummaryGroup
            {
                GroupName = leftGroupName,
                Total = ParseSummaryAmount(leftHeaderText) ?? 0m
            };

            var rightSummary = new SummaryGroup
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
            List<SummaryGroup> summaries,
            bool totalFromItems = false)
        {
            var headerIndex = lines.FindIndex(l => l.Text.Equals(groupName, StringComparison.OrdinalIgnoreCase)
                || l.Text.StartsWith($"{groupName} ", StringComparison.OrdinalIgnoreCase));

            if (headerIndex < 0)
            {
                return;
            }

            var summary = new SummaryGroup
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

        private static void ProcessSummaryItem(SummaryGroup summary, string text, ref string? pendingItem)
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

        private static void AddSummaryItem(SummaryGroup summary, string text)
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

            summary.Items.Add(new SummaryItem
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

        private Transaction? ParseRow(List<PdfWord> row, Dictionary<string, ColumnRange> ranges)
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

            return new Transaction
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
                "dd/MM/yyyy HH:mm",
                "d/M/yyyy H:mm",
                "dd/MM/yyyy",
                "d/M/yyyy",
                "dd-MM-yyyy",
                "d-M-yyyy",
                "dd MMM yyyy",
                "d MMM yyyy",
                "dd MMMM yyyy",
                "d MMMM yyyy"
            };

            return DateTime.TryParseExact(
                value.Trim(),
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out date);
        }

        private static MatchCollection GetDateMatches(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return Regex.Matches(string.Empty, "a^");
            }

            return Regex.Matches(
                value,
                @"\d{1,2}[/-]\d{1,2}[/-]\d{4}|\d{1,2}\s+[A-Za-z]{3,9}\s+\d{4}",
                RegexOptions.IgnoreCase);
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
