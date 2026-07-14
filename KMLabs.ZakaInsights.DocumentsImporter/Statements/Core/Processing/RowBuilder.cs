using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Processing
{
    public static class RowBuilder
    {
        public static List<List<PdfWord>> BuildRows(List<PdfWord> words)
        {
            const double tolerance = 2.5;

            return words
                .GroupBy(w => new
                {
                    w.PageNumber,
                    RowY = Math.Round(w.Y / tolerance) * tolerance
                })
                .OrderBy(g => g.Key.PageNumber)
                .ThenByDescending(g => g.Key.RowY)
                .Select(g => g.OrderBy(w => w.X).ToList())
                .ToList();
        }
    }

    public static class RowStitcher
    {
        public static List<List<PdfWord>> Stitch(List<List<PdfWord>> rows)
        {
            var result = new List<List<PdfWord>>();
            var lastRowPageNumber = -1;
            var lastRowY = double.NaN;

            foreach (var row in rows)
            {
                var text = string.Join(" ", row.Select(w => w.Text)).Trim();
                var pageNumber = row.FirstOrDefault()?.PageNumber ?? 0;
                var pageHeight = row.FirstOrDefault()?.PageHeight ?? 0;
                var rowY = row.Count == 0 ? double.NaN : row.Average(w => w.Y);

                if (string.IsNullOrWhiteSpace(text) || IsHeaderRow(text))
                    continue;

                if (StartsWithDate(text) || result.Count == 0 || pageNumber != lastRowPageNumber)
                {
                    result.Add(new List<PdfWord>(row));
                    lastRowPageNumber = pageNumber;
                    lastRowY = rowY;
                    continue;
                }

                if (IsLikelyContinuationRow(pageNumber, pageHeight, rowY, lastRowPageNumber, lastRowY))
                {
                    result[^1].AddRange(row);
                }

                lastRowPageNumber = pageNumber;
                lastRowY = rowY;
            }

            return result;
        }

        private static bool StartsWithDate(string text)
        {
            return Regex.IsMatch(text, @"^\d{2}/\d{2}/\d{4}\b");
        }

        private static bool IsHeaderRow(string text)
        {
            return text.Contains("Date", StringComparison.OrdinalIgnoreCase)
                && text.Contains("Description", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLikelyContinuationRow(
            int pageNumber,
            double pageHeight,
            double rowY,
            int lastRowPageNumber,
            double lastRowY)
        {
            const double maxContinuationGap = 18;
            const double bottomFooterMargin = 65;

            return pageNumber == lastRowPageNumber
                && pageHeight > 0
                && !double.IsNaN(rowY)
                && !double.IsNaN(lastRowY)
                && rowY > bottomFooterMargin
                && Math.Abs(lastRowY - rowY) <= maxContinuationGap;
        }
    }

    public static class ColumnDetector
    {
        public static Dictionary<string, ColumnRange> Detect(IReadOnlyList<List<PdfWord>> headerRows)
        {
            var words = headerRows
                .SelectMany(row => row)
                .OrderBy(w => w.X)
                .ThenByDescending(w => w.Y)
                .ToList();

            var columnStarts = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);

            for (var i = 0; i < words.Count; i++)
            {
                var current = words[i];
                var token = Normalize(current.Text);

                switch (token)
                {
                    case "Date":
                    case "Description":
                    case "Category":
                    case "Balance":
                        columnStarts[token] = current.X;
                        break;
                    case "Money":
                    {
                        var next = words
                            .Skip(i + 1)
                            .FirstOrDefault(w =>
                                w.X > current.X &&
                                w.X - current.X <= 40 &&
                                Math.Abs(w.Y - current.Y) <= 18 &&
                                (Normalize(w.Text) == "In" || Normalize(w.Text) == "Out"));

                        if (next != null)
                        {
                            columnStarts[$"Money{Normalize(next.Text)}"] = current.X;
                        }

                        break;
                    }
                    default:
                        if (token.StartsWith("Fee", StringComparison.OrdinalIgnoreCase))
                        {
                            columnStarts["Fee"] = current.X;
                        }

                        break;
                }
            }

            var orderedColumns = columnStarts
                .OrderBy(kvp => kvp.Value)
                .ToList();

            var ranges = new Dictionary<string, ColumnRange>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < orderedColumns.Count; i++)
            {
                var current = orderedColumns[i];
                var start = current.Value - 5;
                var end = i < orderedColumns.Count - 1
                    ? orderedColumns[i + 1].Value - 5
                    : double.MaxValue;

                if (current.Key.Equals("Balance", StringComparison.OrdinalIgnoreCase))
                {
                    start -= 18;
                }

                ranges[current.Key] = new ColumnRange
                {
                    Anchor = current.Value,
                    Start = start,
                    End = end
                };
            }

            return ranges;
        }

        private static string Normalize(string text)
        {
            return text
                .Replace("*", "")
                .Trim();
        }
    }
}
