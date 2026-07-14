using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Reader
{
    /// <summary>
    /// Reads Sage payslip PDF content.
    /// </summary>
    internal sealed class SagePaySlipReader : ISagePaySlipReader
    {
        /// <inheritdoc />
        public IReadOnlyList<SagePaySlipRow> ReadRows(Stream stream)
        {
            using var document = PdfDocument.Open(stream);
            var rows = new List<SagePaySlipRow>();

            foreach (var page in document.GetPages())
            {
                rows.AddRange(ReadPageRows(page));
            }

            return rows;
        }

        private static IEnumerable<SagePaySlipRow> ReadPageRows(Page page)
        {
            var groupedRows = page.GetWords()
                .GroupBy(word => Math.Round(word.BoundingBox.Bottom / 2, MidpointRounding.AwayFromZero) * 2)
                .OrderByDescending(group => group.Key);

            foreach (var row in groupedRows)
            {
                var words = row.OrderBy(word => word.BoundingBox.Left).ToList();
                var text = string.Join(" ", words.Select(word => word.Text)).Trim();

                yield return new SagePaySlipRow(
                    text,
                    TextInRange(words, 25, 160),
                    TextInRange(words, 160, 205),
                    TextInRange(words, 205, 340),
                    TextInRange(words, 340, 385),
                    TextInRange(words, 385, 520),
                    TextInRange(words, 520, 580));
            }
        }

        private static string? TextInRange(IEnumerable<Word> words, double from, double to)
        {
            var value = string.Join(
                    " ",
                    words
                        .Where(word => word.BoundingBox.Left >= from && word.BoundingBox.Left < to)
                        .OrderBy(word => word.BoundingBox.Left)
                        .Select(word => word.Text))
                .Trim();

            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
    }
}
