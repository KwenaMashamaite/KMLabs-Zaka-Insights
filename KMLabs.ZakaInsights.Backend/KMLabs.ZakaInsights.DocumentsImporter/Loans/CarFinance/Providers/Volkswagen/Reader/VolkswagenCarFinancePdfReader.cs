using UglyToad.PdfPig;

namespace KMLabs.ZakaInsights.DocumentsImporter.Loans.CarFinance.Providers.Volkswagen.Reader;

/// <summary>Extracts visual rows from a Volkswagen Financial Services PDF, preserving column order.</summary>
internal sealed class VolkswagenCarFinancePdfReader
{
    /// <summary>Reads each page of a finance PDF into visually ordered text rows.</summary>
    /// <param name="stream">The provider statement PDF stream.</param>
    /// <param name="ct">A token checked while reading the document pages.</param>
    /// <returns>Text rows in page order, preserving the position of words within each row.</returns>
    public IReadOnlyList<string> Read(Stream stream, CancellationToken ct)
    {
        using var document = PdfDocument.Open(stream);
        var lines = new List<string>();
        foreach (var page in document.GetPages())
        {
            ct.ThrowIfCancellationRequested();
            var words = page.GetWords()
                .GroupBy(word => Math.Round(word.BoundingBox.Bottom / 2, MidpointRounding.AwayFromZero) * 2)
                .OrderByDescending(group => group.Key);
            foreach (var row in words)
            {
                lines.Add(string.Join(" ", row.OrderBy(word => word.BoundingBox.Left).Select(word => word.Text)));
            }
        }

        return lines;
    }
}
