using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;
using UglyToad.PdfPig;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Reader
{
    public class CapitecPdfReader : ICapitecPdfReader
    {
        public List<PdfWord> Read(Stream stream)
        {
            using var doc = PdfDocument.Open(stream);

            return doc.GetPages()
                .SelectMany(p => p.GetWords().Select(w => new PdfWord
                {
                    PageNumber = p.Number,
                    PageHeight = p.Height,
                    Text = w.Text,
                    X = w.BoundingBox.Left,
                    Right = w.BoundingBox.Right,
                    Y = w.BoundingBox.Bottom
                }))
                .ToList();
        }
    }
}
