namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Discovery.Reader
{
    using UglyToad.PdfPig;
    using UglyToad.PdfPig.Content;

    public class DiscoveryPdfReader : IDiscoveryPdfReader
    {
        public List<string> ReadLines(Stream stream)
        {
            using var doc = PdfDocument.Open(stream);

            var lines = new List<string>();

            foreach (var page in doc.GetPages())
            {
                lines.AddRange(ReadPageLines(page));
            }

            return lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToList();
        }

        private static IEnumerable<string> ReadPageLines(Page page)
        {
            return page.GetWords()
                .GroupBy(w => Math.Round(w.BoundingBox.Bottom / 2, MidpointRounding.AwayFromZero) * 2)
                .OrderByDescending(g => g.Key)
                .Select(g => string.Join(" ", g.OrderBy(w => w.BoundingBox.Left).Select(w => w.Text)).Trim())
                .Where(l => !string.IsNullOrWhiteSpace(l));
        }
    }
}
