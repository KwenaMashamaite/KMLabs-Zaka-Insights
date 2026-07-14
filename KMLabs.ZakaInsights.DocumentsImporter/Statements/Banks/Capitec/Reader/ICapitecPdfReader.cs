using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Banks.Capitec.Reader
{
    public interface ICapitecPdfReader
    {
        List<PdfWord> Read(Stream stream);
    }
}
